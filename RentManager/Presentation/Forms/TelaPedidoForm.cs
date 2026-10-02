using RentManager.AppServices.DTOs;
using RentManager.Data.Entities;
using RentManager.Data;
using RentManager.Presentation.Forms;
using Microsoft.EntityFrameworkCore;
using System.Data;
using System.Diagnostics;
using System.Globalization;
using Microsoft.Extensions.DependencyInjection;
using RentManager.Models;
using RentManager.Services;
using MySqlX.XDevAPI;
using RentManager.Utils;

namespace RentManager
{
    public partial class TelaPedidoForm : Form
    {
        private readonly RentManagerDataBase _db;
        private Button botaoBuscarProduto;
        private int linhaAtualComBotao = 0;
        private bool baixaRealizada = false;
        private int? _pedidoId = null;
        private Dictionary<int, int> _quantidadesOriginais = new();
        private Dictionary<int, int> _estoqueOriginal = new();

        #region Contrutores e Inicializadores do Form
        public TelaPedidoForm(RentManagerDataBase db)
        {
            InitializeComponent();
            _db = db;
            ConfigurarBotaoBuscaProduto();

            dataGridViewProdutosLocacao.Resize += (s, e) => AtualizarPosicaoBotao();
            dataGridViewProdutosLocacao.Scroll += (s, e) => AtualizarPosicaoBotao();
            dataGridViewProdutosLocacao.RowsRemoved += (s, e) => AtualizarPosicaoBotao();
            this.Shown += TelaPedido_Shown;
            dataGridViewProdutosLocacao.EditMode = DataGridViewEditMode.EditOnEnter;
            dataGridViewProdutosLocacao.StandardTab = false;
           
        }

        public TelaPedidoForm(RentManagerDataBase db, int pedidoId) : this(db)
        {
            _pedidoId = pedidoId;
            CarregarPedido(pedidoId);
            this.Load += (s, e) => CarregarPedido(pedidoId);
        }

        private void CarregarPedido(int pedidoId)
        {


            var pedido = _db.Pedidos
                .Include(p => p.Produtos)
                    .ThenInclude(pp => pp.Produto)
                .Include(p => p.Cliente)
                    .ThenInclude(c => c.Contatos)
                .FirstOrDefault(p => p.ID == pedidoId);

            if (pedido == null)
            {
                MessageBox.Show("Pedido não encontrado.");
                return;
            }
            if (pedido.Status == "CANCELADO")
                AtualizarVisualCancelado();

            // Carregar cache de quantidades originais
            _quantidadesOriginais = pedido.Produtos
                .ToDictionary(pp => pp.ProdutoId, pp => pp.Quantidade);

            // Carregar cache de estoque original
            _estoqueOriginal = pedido.Produtos
                .ToDictionary(pp => pp.ProdutoId, pp => pp.Produto.Quantidade);

            // Desabilita eventos temporariamente
            dataGridViewProdutosLocacao.CellEndEdit -= dataGridViewProdutosLocacao_CellEndEdit;
            dateTimePickerDataPedido.ValueChanged -= dateTimePickerDataPedido_ValueChanged;

            dataGridViewProdutosLocacao.CellEndEdit -= dataGridViewProdutosLocacao_CellEndEdit;
            dataGridViewProdutosLocacao.RowsAdded -= dataGridViewProdutosLocacao_RowsAdded;

            try
            {
                // Preenche dados básicos
                designTextBoxIDPedido.Text = pedido.ID.ToString();
                textBoxIDCliente.Text = pedido.ClienteId.ToString();
                designTextBoxNomeCliente.Text = pedido.Cliente.Nome
                ?? (pedido.Cliente is ClientePJ pjCli ? pjCli.RazaoSocial : "");
                designTextBoxDocumentoCliente.Text = pedido.Cliente.ObterDocumento();
                designTextBoxDescricao.Text = pedido.Observacoes;
                designTextBoxContato.Text = pedido.ContatoNome;
                designTextBoxNumeroContato.Text = pedido.ContatoNumero;
                AtualizarTotalGastoCliente(pedido.ClienteId);
                designTextBoxAcrescimo.Text = pedido.Acrescimo.ToString("N2");
                designTextBoxDesconto.Text = pedido.Desconto.ToString("N2");
                dataGridViewTelefones.Rows.Clear();
                if (pedido.Cliente.Contatos != null)
                {
                    foreach (var contato in pedido.Cliente.Contatos.OrderBy(c => c.ID))
                    {
                        dataGridViewTelefones.Rows.Add(contato.NomeContato, contato.Telefone);
                    }
                }
                dateTimePickerDataPedido.Value = pedido.DataPedido;
                dateTimePickerEntrega.Value = pedido.DataEntrega;
                dateTimePickerRetirada.Value = pedido.DataRetirada;



                var perdas = _db.PerdaProdutos
                    .Include(p => p.Produto)
                    .Where(p => p.PedidoId == pedido.ID)
                    .ToList();

                decimal totalQuebra = perdas.Sum(p => p.Quantidade * p.Produto.PrecoReposicao);

                designTextBoxTotalValorQuebra.Text = totalQuebra.ToString("N2");
                CarregarTooltipQuebra(perdas);

                // Limpa e preenche o grid COMPLETO de uma vez
                dataGridViewProdutosLocacao.Rows.Clear();

                foreach (var item in pedido.Produtos)
                {
                    string descricaoCompleta = $"{item.Produto.Nome} {item.Produto.Material} {item.Produto.Modelo} {item.Produto.Especificacao}".Trim();

                    int estoqueDisponivel = CalcularEstoqueDisponivel(item.ProdutoId, pedido.DataPedido);

                    dataGridViewProdutosLocacao.Rows.Add(
                        item.ProdutoId,
                        descricaoCompleta,
                        estoqueDisponivel,
                        item.Quantidade,
                        item.ValorUnitario,
                        item.Produto.PrecoReposicao,
                        item.Quantidade * item.ValorUnitario
                    );
                }
            }
            finally
            {
                // Reabilita eventos
                dataGridViewProdutosLocacao.CellEndEdit += dataGridViewProdutosLocacao_CellEndEdit;
                dateTimePickerDataPedido.ValueChanged += dateTimePickerDataPedido_ValueChanged;

                dataGridViewProdutosLocacao.CellEndEdit += dataGridViewProdutosLocacao_CellEndEdit;
                dataGridViewProdutosLocacao.RowsAdded += dataGridViewProdutosLocacao_RowsAdded;
            }

            CarregarPagamentos();
            AtualizarSaldoDoPedido();
            CarregarSaldoDoCliente();
            GarantirLinhaInicial();
            AtualizarPosicaoBotao();
        }

        private void TelaPedidoForm_Load(object sender, EventArgs e)
        {
            SistemaUpperCase.AplicarMaiusculo(this);

            if (!_pedidoId.HasValue)
            {
                dateTimePickerDataPedido.Value = DateTime.Today;
                dateTimePickerEntrega.Value = DateTime.Today;
                dateTimePickerRetirada.Value = DateTime.Today.AddDays(1);
            }
        }

        private void TelaPedido_Shown(object sender, EventArgs e)
        {
            GarantirLinhaInicial();
            AtualizarPosicaoBotao();
        }
        public void CarregarPedidoPorId(int pedidoId)
        {
            _pedidoId = pedidoId;
            CarregarPedido(pedidoId);
        }

        private static string FormatarTelefone(string telefone)
        {
            // Remove tudo que não for dígito
            string numeros = new string(telefone.Where(char.IsDigit).ToArray());

            return numeros.Length switch
            {
                11 => $"({numeros[..2]}){numeros[2..7]}-{numeros[7..]}",   // celular: (99)99999-9999
                10 => $"({numeros[..2]}){numeros[2..6]}-{numeros[6..]}",   // fixo:    (99)9999-9999
                9 => $"{numeros[..5]}-{numeros[5..]}",                    // sem DDD celular
                8 => $"{numeros[..4]}-{numeros[4..]}",                    // sem DDD fixo
                _ => telefone                                              // não reconhecido, deixa como está
            };
        }
        #endregion

        #region Parte do cliente

        private void bntBuscarCliente_Click(object sender, EventArgs e)
        {
            var form = ServiceLocator.Provider.GetRequiredService<FiltroClientePedidoForm>();
            form.ShowDialog();
        }
        //Pega as informações necessarias do cliente e preenche as textbox
        public void PreencherCamposCliente(int id, string nome, string documento)
        {
            textBoxIDCliente.Text = id.ToString();
            designTextBoxNomeCliente.Text = nome;
            designTextBoxDocumentoCliente.Text = documento;
            // Limpar grid de contatos
            dataGridViewTelefones.Rows.Clear();

            // Buscar contatos do cliente

            var contatos = _db.Contatos
                             .Where(c => c.ClienteID == id)
                             .OrderBy(c => c.ID)
                             .ToList();

            // Preencher grid de contatos
            foreach (var contato in contatos)
            {
                dataGridViewTelefones.Rows.Add(contato.NomeContato, contato.Telefone);
            }
            CarregarSaldoDoCliente();
            AtualizarTotalGastoCliente(id);
        }
        private void designButtonEditarCliente_Click(object sender, EventArgs e)
        {
            if (string.IsNullOrWhiteSpace(textBoxIDCliente.Text))
            {
                MessageBox.Show("Nenhum cliente selecionado para edição.", "Atenção", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            int clienteId = int.Parse(textBoxIDCliente.Text);

            var db = _db;
            var cliente = db.Clientes
                            .Include(c => c.Contatos)
                            .FirstOrDefault(c => c.ID == clienteId);

            if (cliente == null)
            {
                MessageBox.Show("Cliente não encontrado no banco de dados.", "Erro", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            using (var formCliente = new CadastroClientesForm(db, cliente))
            {
                if (formCliente.ShowDialog() == DialogResult.OK)
                {
                    PreencherCamposCliente(cliente.ID,
                cliente is ClientePF pf ? pf.Nome : ((ClientePJ)cliente).NomeFantasia,
                cliente.ObterDocumento());
                }
            }
        }

        private void designButtonGerarLink_Click(object sender, EventArgs e)
        {
            string numero = designTextBoxNumeroContato.Text.Trim();

            // Remove espaços e caracteres não numéricos
            numero = new string(numero.Where(char.IsDigit).ToArray());

            if (string.IsNullOrWhiteSpace(numero))
            {
                MessageBox.Show("Digite um número de contato válido.");
                return;
            }

            // Monta link no formato do WhatsApp
            string linkWhatsApp = $"https://wa.me/55{numero}"; // 55 = código do Brasil

            // Exibe no LinkLabel
            linkLabelWhatsApp.Tag = linkWhatsApp; // guarda o link dentro do Tag
            linkLabelWhatsApp.Visible = true;
        }

        private void linkLabelWhatsApp_LinkClicked(object sender, LinkLabelLinkClickedEventArgs e)
        {
            if (linkLabelWhatsApp.Tag != null)
            {
                string link = linkLabelWhatsApp.Tag.ToString();
                Process.Start(new ProcessStartInfo
                {
                    FileName = link,
                    UseShellExecute = true // abre no navegador padrão
                });
            }
        }

        private void dateTimePickerDataPedido_ValueChanged(object sender, EventArgs e)
        {
            DateTime novaData = dateTimePickerDataPedido.Value.Date;

            foreach (DataGridViewRow row in dataGridViewProdutosLocacao.Rows)
            {
                // Ignora linhas sem ProdutoID
                if (row.Cells["ProdutoID"].Value == null) continue;

                // Pega o ID do produto
                if (!int.TryParse(row.Cells["ProdutoID"].Value.ToString(), out int produtoId)) continue;

                // Quantidade do pedido atual
                if (!int.TryParse(row.Cells["Quantidade"].Value?.ToString(), out int quantidadePedido)) quantidadePedido = 0;

                // Calcula o estoque disponível para a nova data diretamente do banco
                int estoqueDisponivel = CalcularEstoqueDisponivel(produtoId, novaData);

                // Atualiza a coluna de estoque
                row.Cells["Estoque"].Value = estoqueDisponivel;

                // Ajusta a quantidade do pedido se estiver maior que o disponível
                if (quantidadePedido > estoqueDisponivel)
                {
                    MessageBox.Show($"Atenção: o produto {row.Cells["Produto"].Value} tem apenas {estoqueDisponivel} unidade(s) disponível para a nova data.",
                 "Estoque insuficiente", MessageBoxButtons.OK, MessageBoxIcon.Warning);

                }

                // Recalcula o valor total
                if (!decimal.TryParse(row.Cells["ValorUnitario"].Value?.ToString(), out decimal preco)) preco = 0;
                row.Cells["ValorTotal"].Value = quantidadePedido * preco;
            }
        }

        private void CarregarSaldoDoCliente()
        {
            if (!int.TryParse(textBoxIDCliente.Text, out int clienteId))
                return;

            var db = _db;

            // Busca todos os saldos > 0 desse cliente
            var saldos = db.SaldoPedidos
                .Where(s => s.ClienteId == clienteId && s.Saldo > 0)
                .ToList();

            // Soma dos saldos
            decimal totalSaldo = saldos.Sum(s => s.Saldo);

            // Exibe saldo total
            designTextBoxSaldoCliente.Text = totalSaldo.ToString("N2");

            // Lista IDs dos pedidos que possuem saldo
            if (saldos.Count == 0)
                designTextBoxIDSaldo.Text = "";
            else
                designTextBoxIDSaldo.Text = string.Join(", ", saldos.Select(s => s.PedidoId));
        }
        private void AtualizarTotalGastoCliente(int clienteId)
        {
            var db = _db;

            // Buscar todos os pedidos do cliente
            var pedidosCliente = db.Pedidos
                .Where(p => p.ClienteId == clienteId)
                .Select(p => p.ID)
                .ToList();

            if (pedidosCliente.Count == 0)
            {
                designTextBoxTotalGasto.Text = "0,00";
                return;
            }

            // Somar todos os pagamentos realizados desses pedidos
            decimal totalGasto = db.Pagamentos
                .Where(pg => pedidosCliente.Contains(pg.PedidoId) && pg.Pago == true)
                .Sum(pg => (decimal?)pg.Valor) ?? 0;

            designTextBoxTotalGasto.Text = totalGasto.ToString("N2");
        }
        #endregion

        #region Parte do Botão
        private void ConfigurarBotaoBuscaProduto()
        {
            botaoBuscarProduto = new Button
            {
                Text = "🔍",
                Size = new Size(25, 20),
                Cursor = Cursors.Hand,
                BackColor = Color.LightGray,
                FlatStyle = FlatStyle.Popup
            };
            botaoBuscarProduto.Click += BotaoBuscarProduto_Click;
            Controls.Add(botaoBuscarProduto);
        }
        private void AtualizarPosicaoBotao()
        {
            AtualizarVisibilidadeBotao();
        }
        //Logica para tornar visivel 
        private void AtualizarVisibilidadeBotao()
        {
            // Verifica se deve mostrar o botão
            if (!DeveMostrarBotao())
            {
                botaoBuscarProduto.Visible = false;
                return;
            }

            // Posiciona o botão na célula atual
            PosicionarBotaoNaCelulaAtual();
        }
        //Logica para a aparição do botão
        private bool DeveMostrarBotao()
        {
            // Verifica se há DataGridView e células válidas
            if (dataGridViewProdutosLocacao.CurrentCell == null ||
                dataGridViewProdutosLocacao.Rows.Count == 0)
                return false;

            // Verifica se a coluna atual é "Produto"
            string nomeColunaAtual = dataGridViewProdutosLocacao.CurrentCell.OwningColumn.Name;

            return nomeColunaAtual == "Produto";
        }
        private void PosicionarBotaoNaCelulaAtual()
        {
            int linhaAtual = dataGridViewProdutosLocacao.CurrentCell.RowIndex;
            int colunaAtual = dataGridViewProdutosLocacao.CurrentCell.ColumnIndex;

            // Atualiza a linha atual para o click do botão
            linhaAtualComBotao = linhaAtual;

            // Verifica se a linha está visível
            if (!EstaLinhaVisivel(linhaAtual))
            {
                botaoBuscarProduto.Visible = false;
                return;
            }

            // Calcula a posição do botão
            var cellRect = dataGridViewProdutosLocacao.GetCellDisplayRectangle(colunaAtual, linhaAtual, false);

            if (cellRect.Width > 0 && cellRect.Height > 0)
            {
                Point cellLocation = dataGridViewProdutosLocacao.PointToScreen(
                    new Point(cellRect.Right - botaoBuscarProduto.Width - 3,
                              cellRect.Y + (cellRect.Height - botaoBuscarProduto.Height) / 2));

                botaoBuscarProduto.Location = PointToClient(cellLocation);
                botaoBuscarProduto.Visible = true;
                botaoBuscarProduto.BringToFront();
            }
            else
            {
                botaoBuscarProduto.Visible = false;
            }
        }
        private void bntBuscarCliente_PreviewKeyDown(object sender, PreviewKeyDownEventArgs e)
        {
            if (e.KeyCode == Keys.Enter)
            {
                e.IsInputKey = true; // Previne que Enter seja tratado como click
            }
        }
        private void BotaoBuscarProduto_Click(object sender, EventArgs e)
        {
            AbrirBuscaProduto(linhaAtualComBotao);
        }
        #endregion

        #region Parte do Datagrid
        private bool EstaLinhaVisivel(int linha)
        {
            int primeiraVisivel = dataGridViewProdutosLocacao.FirstDisplayedScrollingRowIndex;
            if (primeiraVisivel < 0) return true;

            int totalVisiveis = dataGridViewProdutosLocacao.DisplayedRowCount(true);
            return linha >= primeiraVisivel && linha < primeiraVisivel + totalVisiveis;
        }

        private void GarantirLinhaInicial()
        {
            if (dataGridViewTelefones.Rows.Count == 0 ||
                (dataGridViewTelefones.Rows.Count == 1 && dataGridViewTelefones.Rows[0].IsNewRow))
            {
                dataGridViewTelefones.Rows.Add();
            }
        }

        private void AbrirBuscaProduto(int linha)
        {
            using var buscaForm = new BuscarProdutosForm(_db);
            if (buscaForm.ShowDialog() == DialogResult.OK)
            {
                var produto = buscaForm.ProdutoSelecionado;
                if (VerificarProdutoDuplicado(produto.ProdutoId, linha))
                    return;

                var row = dataGridViewProdutosLocacao.Rows[linha];

                // Junta as características em uma descrição única
                string descricaoCompleta = $"{produto.Nome} {produto.Material} {produto.Modelo} {produto.Especificacao}".Trim();

                var dataPedido = dateTimePickerDataPedido.Value.Date;
                int estoqueDisponivel = CalcularEstoqueDisponivel(produto.ProdutoId, dataPedido);

                row.Cells["ProdutoID"].Value = produto.ProdutoId;
                row.Cells["Produto"].Value = descricaoCompleta;
                row.Cells["Estoque"].Value = estoqueDisponivel;
                row.Cells["ValorUnitario"].Value = produto.ValorUnitario;
                row.Cells["ValorReposicao"].Value = produto.ValorReposicao;

                // Move o foco para a célula de quantidade
                BeginInvoke((Action)(() =>
                {
                    dataGridViewProdutosLocacao.CurrentCell = row.Cells["Quantidade"];
                    dataGridViewProdutosLocacao.BeginEdit(true);
                }));
            }
        }

        //Evento que contem a logica de preencher todas as informações do produto selecionado
        private void dataGridViewProdutosLocacao_CellEndEdit(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0) return;

            string coluna = dataGridViewProdutosLocacao.Columns[e.ColumnIndex].Name;

            // Se alterou ProdutoID
            if (coluna == "ProdutoID")
            {
                var cellValue = dataGridViewProdutosLocacao.Rows[e.RowIndex].Cells["ProdutoID"].Value?.ToString();
                if (int.TryParse(cellValue, out int novoProdutoId) && novoProdutoId > 0)
                {
                    PreencherProdutoNoDataGridView(novoProdutoId, e.RowIndex);
                }
                return;
            }

            if (coluna != "Quantidade") return;

            var row = dataGridViewProdutosLocacao.Rows[e.RowIndex];
            if (!int.TryParse(row.Cells["ProdutoID"].Value?.ToString(), out int produtoId)) return;
            if (!int.TryParse(row.Cells["Quantidade"].Value?.ToString(), out int quantidadeNova)) return;

            int estoqueDisponivel = CalcularEstoqueDisponivel(produtoId, dateTimePickerDataPedido.Value);

            if (_pedidoId.HasValue) // Pedido existente
            {
                int quantidadeAntiga = ObterQuantidadeOriginalPedido(produtoId);
                int diferenca = quantidadeNova - quantidadeAntiga;

                if (diferenca > 0 && diferenca > estoqueDisponivel)
                {
                    MessageBox.Show($"Estoque insuficiente! Disponível: {estoqueDisponivel}", "Atenção", MessageBoxButtons.OK, MessageBoxIcon.Warning);

                }
            }
            else // Novo pedido
            {
                if (quantidadeNova > estoqueDisponivel)
                {
                    MessageBox.Show($"Quantidade maior que disponível ({estoqueDisponivel})!", "Atenção", MessageBoxButtons.OK, MessageBoxIcon.Warning);

                }
            }
            string erroComponentes = VerificarEstoqueComponentes(produtoId, quantidadeNova, dateTimePickerDataPedido.Value.Date);
            if (erroComponentes != null)
                MessageBox.Show(erroComponentes, "Componentes indisponíveis", MessageBoxButtons.OK, MessageBoxIcon.Warning);

            // Recalcula valor total
            decimal.TryParse(row.Cells["ValorUnitario"].Value?.ToString(), out decimal preco);
            row.Cells["ValorTotal"].Value = quantidadeNova * preco;

            row.Cells["Estoque"].Value = estoqueDisponivel;

            AtualizarTotais();


        }

        private bool VerificarProdutoDuplicado(int produtoId, int linhaAtual)
        {
            for (int i = 0; i < dataGridViewProdutosLocacao.Rows.Count; i++)
            {
                if (i == linhaAtual) continue; // Ignora a linha atual

                var cellValue = dataGridViewProdutosLocacao.Rows[i].Cells["ProdutoID"].Value;
                if (cellValue != null && int.TryParse(cellValue.ToString(), out int id))
                {
                    if (id == produtoId)
                    {
                        MessageBox.Show(
                            $"Produto já adicionado na linha {i + 1}.",
                            "Produto duplicado",
                            MessageBoxButtons.OK,
                            MessageBoxIcon.Warning
                        );
                        return true; // encontrou duplicado
                    }
                }
            }
            return false; // não encontrou duplicado
        }

        //Metodo que centraliza a logica de preencher o produto e converte tudo para DTO
        private void PreencherProdutoNoDataGridView(int produtoId, int rowIndex)
        {


            // Busca e converte para DTO 
            var produtoDTO = _db.Produtos
                .Where(p => p.ID == produtoId)
                .Select(p => new ProdutoDTO
                {
                    ProdutoId = p.ID,
                    Nome = p.Nome,
                    Material = p.Material,
                    Modelo = p.Modelo,
                    Especificacao = p.Especificacao,
                    QuantidadeEstoque = p.Quantidade,
                    ValorUnitario = p.PrecoLocacao,
                    ValorReposicao = p.PrecoReposicao
                })
                .FirstOrDefault();

            if (produtoDTO == null)
            {
                MessageBox.Show("Produto não encontrado!");
                dataGridViewProdutosLocacao.Rows[rowIndex].Cells["ProdutoID"].Value = "";
                return;
            }
            if (VerificarProdutoDuplicado(produtoDTO.ProdutoId, rowIndex))
            {
                var linhaDuplicada = dataGridViewProdutosLocacao.Rows[rowIndex];
                linhaDuplicada.Cells["ProdutoID"].Value = null;
                linhaDuplicada.Cells["Produto"].Value = null;
                linhaDuplicada.Cells["Estoque"].Value = null;
                linhaDuplicada.Cells["ValorUnitario"].Value = null;
                linhaDuplicada.Cells["ValorReposicao"].Value = null;
                linhaDuplicada.Cells["Quantidade"].Value = null;
                linhaDuplicada.Cells["ValorTotal"].Value = null;
                return;
            }

            // Monta a descrição
            string descricaoCompleta = $"{produtoDTO.Nome} {produtoDTO.Material} {produtoDTO.Modelo} {produtoDTO.Especificacao}".Trim();

            // Calcula o estoque disponível para a data selecionada
            var dataPedido = dateTimePickerDataPedido.Value.Date;
            int estoqueDisponivel = CalcularEstoqueDisponivel(produtoDTO.ProdutoId, dataPedido);

            // Preenche no DataGridView
            var row = dataGridViewProdutosLocacao.Rows[rowIndex];
            row.Cells["ProdutoID"].Value = produtoDTO.ProdutoId;
            row.Cells["Produto"].Value = descricaoCompleta;
            row.Cells["Estoque"].Value = estoqueDisponivel;
            row.Cells["ValorUnitario"].Value = produtoDTO.ValorUnitario;
            row.Cells["ValorReposicao"].Value = produtoDTO.ValorReposicao;

        }

        // Método para calcular o estoque disponível considerando as reservas da data
        private int CalcularEstoqueDisponivel(int produtoId, DateTime data)
        {
            var db = _db;

            // Busca o estoque total do produto diretamente do banco
            int estoqueTotal = db.Produtos
                .Where(p => p.ID == produtoId)
                .Select(p => p.Quantidade)
                .FirstOrDefault();

            // Soma todas as quantidades já reservadas para a data específica
            int quantidadeReservada = db.SaldosPorData
                .Where(s => s.ProdutoId == produtoId && s.Data.Date == data.Date)
                .Sum(s => s.QuantidadeReservada);

            return estoqueTotal - quantidadeReservada;
        }
        private string VerificarEstoqueComponentes(int produtoPaiId, int quantidadeSolicitada, DateTime dataPedido)
        {
            var componentes = _db.ProdutosComponentes
                .Include(pc => pc.ProdutoFilho)
                .Where(pc => pc.ProdutoPaiId == produtoPaiId)
                .ToList();

            if (!componentes.Any()) return null; // produto simples, sem componentes

            var erros = new List<string>();

            foreach (var comp in componentes)
            {
                int necessario = comp.QuantidadePorUnidade * quantidadeSolicitada;
                int disponivel = CalcularEstoqueDisponivel(comp.ProdutoFilhoId, dataPedido);

                if (disponivel < necessario)
                {
                    string nome = $"{comp.ProdutoFilho.Nome} {comp.ProdutoFilho.Material} {comp.ProdutoFilho.Modelo}".Trim();
                    erros.Add($"• {nome}: necessário {necessario}, disponível {disponivel}");
                }
            }

            if (!erros.Any()) return null;

            return "Componentes insuficientes para a data selecionada:\n\n" + string.Join("\n", erros);
        }
        private void AjustarReservaComponentes(int produtoPaiId, int quantidadeSolicitada, int quantidadeAntiga, DateTime dataPedido)
        {
            var componentes = _db.ProdutosComponentes
                .Where(pc => pc.ProdutoPaiId == produtoPaiId)
                .ToList();

            foreach (var comp in componentes)
            {
                int diferenca = (comp.QuantidadePorUnidade * quantidadeSolicitada)
                              - (comp.QuantidadePorUnidade * quantidadeAntiga);

                if (diferenca == 0) continue;

                var saldo = _db.SaldosPorData.FirstOrDefault(
                    s => s.ProdutoId == comp.ProdutoFilhoId && s.Data.Date == dataPedido.Date);

                if (saldo != null)
                {
                    saldo.QuantidadeReservada += diferenca;
                    if (saldo.QuantidadeReservada <= 0)
                        _db.SaldosPorData.Remove(saldo);
                }
                else if (diferenca > 0)
                {
                    _db.SaldosPorData.Add(new SaldoEstoqueData
                    {
                        ProdutoId = comp.ProdutoFilhoId,
                        Data = dataPedido.Date,
                        QuantidadeReservada = diferenca
                    });
                }
            }
        }

        private int ObterQuantidadeOriginalPedido(int produtoId)
        {
            return _quantidadesOriginais.TryGetValue(produtoId, out int qtd) ? qtd : 0;
        }

        private void dataGridViewProdutosLocacao_CellFormatting(object sender, DataGridViewCellFormattingEventArgs e)
        {
            if (dataGridViewProdutosLocacao.Columns[e.ColumnIndex].Name == "Quantidade" ||
        dataGridViewProdutosLocacao.Columns[e.ColumnIndex].Name == "Estoque")
            {
                if (e.Value != null && int.TryParse(e.Value.ToString(), out int valorInt))
                {
                    e.Value = valorInt.ToString("N0");
                    e.FormattingApplied = true;
                }
            }

            if (dataGridViewProdutosLocacao.Columns[e.ColumnIndex].Name == "ValorUnitario" ||
                dataGridViewProdutosLocacao.Columns[e.ColumnIndex].Name == "ValorTotal" ||
                dataGridViewProdutosLocacao.Columns[e.ColumnIndex].Name == "ValorReposicao")
            {
                if (e.Value != null && decimal.TryParse(e.Value.ToString(), out decimal valorDecimal))
                {
                    e.Value = valorDecimal.ToString("C2"); // Duas casas decimais, com vírgula
                    e.FormattingApplied = true;
                }
            }
        }

        private void dataGridViewProdutosLocacao_RowsAdded(object sender, DataGridViewRowsAddedEventArgs e)
        {
            if (dataGridViewProdutosLocacao.IsHandleCreated)
            {
                BeginInvoke((Action)(() => AtualizarPosicaoBotao()));
            }
            else
            {
                // Se o handle ainda não existe, você pode adiar para o evento Shown
                this.Shown += (s, e) =>
                {
                    BeginInvoke((Action)(() => AtualizarPosicaoBotao()));
                };
            }
        }

        //Evento vinculado ao datagrid que quando troca de celula chama o metodo de visualização do botão
        private void dataGridViewProdutosLocacao_CurrentCellChanged(object sender, EventArgs e)
        {
            AtualizarPosicaoBotao();
        }

        //Evento vinculado ao datagrid que faz implementa o previewKeyDown
        private void dataGridViewProdutosLocacao_EditingControlShowing(object sender, DataGridViewEditingControlShowingEventArgs e)
        {
            e.Control.PreviewKeyDown -= EditingControl_PreviewKeyDown;
            e.Control.PreviewKeyDown += EditingControl_PreviewKeyDown;
        }

        //logica para fazer o foco voltar para a primeira celula
        private void EditingControl_PreviewKeyDown(object sender, PreviewKeyDownEventArgs e)
        {
            if (e.KeyCode != Keys.Enter) return;

            e.IsInputKey = true;

            var dgv = dataGridViewProdutosLocacao;
            if (dgv.CurrentCell == null) return;

            string nomeColunaAtual = dgv.CurrentCell.OwningColumn.Name;
            int rowAtual = dgv.CurrentCell.RowIndex;

            // Finaliza a edição da célula atual
            dgv.EndEdit();

            switch (nomeColunaAtual)
            {
                case "ProdutoID":
                    BeginInvoke((Action)(() =>
                    {
                        var row = dgv.Rows[rowAtual];
                        var produtoValue = row.Cells["Produto"].Value;

                        if (produtoValue != null && !string.IsNullOrEmpty(produtoValue.ToString()))
                        {
                            // Se produto foi preenchido, pula direto para Quantidade
                            NavigateToColumn(dgv, rowAtual, "Quantidade");
                        }
                        else
                        {
                            // Se não tem produto, vai para a coluna Produto para aparecer o botão
                            NavigateToColumn(dgv, rowAtual, "Produto");
                        }
                    }));
                    break;
                case "Produto":
                    NavigateToColumn(dgv, rowAtual, "Quantidade");
                    break;

                case "Quantidade":
                    NavigateToNextRowOrReuse(dgv, rowAtual);
                    break;
            }
        }

        private void NavigateToColumn(DataGridView dgv, int row, string columnName)
        {
            BeginInvoke((Action)(() =>
            {
                if (dgv.Columns.Contains(columnName))
                {
                    int columnIndex = dgv.Columns[columnName].Index;
                    dgv.CurrentCell = dgv.Rows[row].Cells[columnIndex];
                    dgv.BeginEdit(true);
                }
            }));
        }

        private void NavigateToNextRowOrReuse(DataGridView dgv, int currentRow)
        {
            BeginInvoke((Action)(() =>
            {
                int targetRow = currentRow + 1;

                // Se está na última linha visível, cria nova
                if (currentRow == dgv.RowCount - 1)
                {
                    dgv.Rows.Add();
                    targetRow = dgv.RowCount - 1;
                }
                else
                {
                    // Caso contrário, só navega para a próxima linha existente
                    targetRow = Math.Min(targetRow, dgv.RowCount - 1);
                }

                // Navega para ProdutoID da linha alvo
                if (dgv.Columns.Contains("ProdutoID"))
                {
                    int columnIndex = dgv.Columns["ProdutoID"].Index;
                    dgv.CurrentCell = dgv.Rows[targetRow].Cells[columnIndex];
                    dgv.BeginEdit(true);
                }
            }));
        }

        private void dataGridViewProdutosLocacao_CellBeginEdit(object sender, DataGridViewCellCancelEventArgs e)
        {
            // Se é a coluna Produto e já tem um produto selecionado, cancela a edição
            if (dataGridViewProdutosLocacao.Columns[e.ColumnIndex].Name == "Produto")
            {
                var row = dataGridViewProdutosLocacao.Rows[e.RowIndex];
                var produtoId = row.Cells["ProdutoID"].Value;

                // Se já tem um produto selecionado (ProdutoID preenchido), não permite editar
                if (produtoId != null && !string.IsNullOrEmpty(produtoId.ToString()) &&
                    int.TryParse(produtoId.ToString(), out int id) && id > 0)
                {
                    e.Cancel = true; // Cancela a edição
                }
            }
        }

        // Metodo para Criar um Contador de linhas
        private void dataGridViewProdutosLocacao_RowPostPaint(object sender, DataGridViewRowPostPaintEventArgs e)
        {
            if (dataGridViewProdutosLocacao.Rows[e.RowIndex].IsNewRow)
                return;

            string numeroLinha = (e.RowIndex + 1).ToString();
            using (SolidBrush brush = new SolidBrush(Color.Black))
            {
                StringFormat format = new StringFormat()
                {
                    Alignment = StringAlignment.Center,
                    LineAlignment = StringAlignment.Center
                };

                e.Graphics.DrawString(
                    numeroLinha,
                    dataGridViewProdutosLocacao.Font,
                    brush,
                    e.RowBounds.Left + (dataGridViewProdutosLocacao.RowHeadersWidth / 2),
                    e.RowBounds.Top + (e.RowBounds.Height / 2),
                    format
                );
            }
        }

        //Remoção de linhas
        private void dataGridViewProdutosLocacao_RowHeaderMouseClick(object sender, DataGridViewCellMouseEventArgs e)
        {
            if (e.Button == MouseButtons.Right) // só com botão direito
            {
                // Confirmação antes de excluir
                var confirmar = MessageBox.Show(
                    "Deseja excluir esta linha?",
                    "Confirmação",
                    MessageBoxButtons.YesNo,
                    MessageBoxIcon.Question);

                if (confirmar == DialogResult.Yes)
                {
                    if (!dataGridViewProdutosLocacao.Rows[e.RowIndex].IsNewRow)
                    {
                        dataGridViewProdutosLocacao.Rows.RemoveAt(e.RowIndex);
                        AtualizarTotais();
                    }
                }
            }
        }
        #endregion

        #region Parte do Pagamento

        private void CarregarPagamentos()
        {
            if (!_pedidoId.HasValue)
                return;

            var db = _db;

            var pagamentos = db.Pagamentos
                .Where(p => p.PedidoId == _pedidoId.Value)
                .OrderBy(p => p.DataPagamento)
                .ToList();

            // Desabilita evento temporariamente
            dataGridViewPagamentos.CellValueChanged -= dataGridViewPagamentos_CellValueChanged;

            try
            {
                dataGridViewPagamentos.Rows.Clear();

                foreach (var pag in pagamentos)
                {
                    int rowIndex = dataGridViewPagamentos.Rows.Add(
                        pag.Id,
                        pag.FormaPagamento,
                        pag.DataPagamento,
                        pag.Valor,
                        pag.Pago
                    );

                    AtualizarCorLinha(rowIndex);

                }
            }
            finally
            {
                // Reabilita evento
                dataGridViewPagamentos.CellValueChanged += dataGridViewPagamentos_CellValueChanged;
            }

            AtualizarSaldo();
            AtualizarTotais();

        }

        private decimal CalcularTotalPedido()
        {
            decimal subtotal = 0;
            decimal acrescimo = 0;
            decimal desconto = 0;
            decimal quebra = 0;

            decimal.TryParse(designTextBoxSubTotal.Text, out subtotal);
            decimal.TryParse(designTextBoxAcrescimo.Text, out acrescimo);
            decimal.TryParse(designTextBoxDesconto.Text, out desconto);
            decimal.TryParse(designTextBoxTotalValorQuebra.Text, out quebra);

            decimal total = subtotal + acrescimo + quebra - desconto;

            designTextBoxValorTotal.Text = total.ToString("N2");
            return total;
        }

        private void AtualizarSaldoDoPedido()
        {


            decimal total = CalcularTotalPedido();

            decimal totalPago = _db.Pagamentos
            .Where(p => p.PedidoId == _pedidoId.Value && p.Pago)
            .Sum(p => (decimal?)p.Valor) ?? 0;

            decimal saldo = total - totalPago;

            designTextBoxSaldoPedido.Text = saldo.ToString("N2");

        }

        private void AtualizarSaldo()
        {
            // Pega o total do pedido
            if (!decimal.TryParse(designTextBoxValorTotal.Text, out decimal totalPedido))
                totalPedido = 0;

            decimal totalPago = 0;

            // Percorre as linhas do DataGrid
            foreach (DataGridViewRow row in dataGridViewPagamentos.Rows)
            {
                if (row.IsNewRow) continue;

                bool pago = false;
                decimal valor = 0;

                // Verifica se o checkbox foi marcado
                if (row.Cells["Pago"].Value != null && row.Cells["Pago"].Value is bool)
                    pago = (bool)row.Cells["Pago"].Value;

                // Pega o valor digitado
                if (row.Cells["Valor"].Value != null)
                    decimal.TryParse(row.Cells["Valor"].Value.ToString(), out valor);

                if (pago)
                    totalPago += valor;
            }

            // Calcula saldo restante
            decimal saldo = totalPedido - totalPago;

            // Atualiza a TextBox de saldo
            designTextBoxSaldoPedido.Text = saldo.ToString("N2");
        }
        private void AtualizarTotais()
        {
            decimal subTotal = 0;
            decimal acrescimo = 0;
            decimal desconto = 0;
            decimal total = 0;
            decimal totalPago = 0;
            decimal saldo = 0;
            decimal valorQuebra = 0;

            // Soma os valores dos produtos
            foreach (DataGridViewRow row in dataGridViewProdutosLocacao.Rows)
            {
                if (row.IsNewRow) continue;

                if (row.Cells["ValorTotal"]?.Value != null &&
                    decimal.TryParse(row.Cells["ValorTotal"].Value.ToString(), out decimal valorTotalProdutos))
                {
                    subTotal += valorTotalProdutos;
                }
            }

            // Lê acrescimo, desconto e quebra
            decimal.TryParse(designTextBoxAcrescimo.Text, out acrescimo);
            decimal.TryParse(designTextBoxDesconto.Text, out desconto);
            decimal.TryParse(
    designTextBoxTotalValorQuebra.Text,
    System.Globalization.NumberStyles.Currency,
    new System.Globalization.CultureInfo("pt-BR"),
    out valorQuebra);

            // Calcula valor total
            total = subTotal + acrescimo + valorQuebra - desconto;

            // Soma pagamentos marcados como "Pago"
            foreach (DataGridViewRow row in dataGridViewPagamentos.Rows)
            {
                if (row.IsNewRow) continue;

                bool pago = false;
                if (row.Cells["Pago"] is DataGridViewCheckBoxCell checkCell && checkCell.Value != null)
                    pago = (bool)checkCell.Value;

                if (pago && row.Cells["Valor"]?.Value != null &&
                    decimal.TryParse(row.Cells["Valor"].Value.ToString(), out decimal valorPago))
                {
                    totalPago += valorPago;
                }
            }

            // Calcula saldo
            saldo = total - totalPago;

            // Atualiza as TextBox
            designTextBoxSubTotal.Text = subTotal.ToString("N2");
            designTextBoxValorTotal.Text = total.ToString("N2");
            designTextBoxSaldoPedido.Text = saldo.ToString("N2");
        }
        private void designTextBoxAcrescimo_TextChanged(object sender, EventArgs e)
        {
            AtualizarTotais();

        }

        private void designTextBoxDesconto_TextChanged(object sender, EventArgs e)
        {
            AtualizarTotais();

        }
        private void designTextBoxTotalValorQuebra_TextChanged(object sender, EventArgs e)
        {
            AtualizarTotais();
        }
        private void CarregarTooltipQuebra(List<PerdaProduto> perdas)
        {
            if (perdas == null || perdas.Count == 0)
            {
                toolTipQuebra.SetToolTip(designTextBoxTotalValorQuebra, "Nenhuma quebra registrada.");
                return;
            }

            string texto = "";

            foreach (var p in perdas)
            {
                texto += $"{p.Produto.Nome} – {p.Quantidade} unidade(s)\n";
            }

            toolTipQuebra.SetToolTip(designTextBoxTotalValorQuebra, texto.Trim());
        }
        private void dataGridViewPagamentos_CurrentCellDirtyStateChanged(object sender, EventArgs e)
        {
            // Necessário para que o check seja "confirmado" logo ao clicar
            if (dataGridViewPagamentos.IsCurrentCellDirty)
            {
                dataGridViewPagamentos.CommitEdit(DataGridViewDataErrorContexts.Commit);
            }
        }

        private void dataGridViewPagamentos_CellValueChanged(object sender, DataGridViewCellEventArgs e)
        {
            AtualizarSaldo();
            AtualizarTotais();
        }

        private void dataGridViewPagamentos_RowLeave(object sender, DataGridViewCellEventArgs e)
        {
            AtualizarCorLinha(e.RowIndex);
        }

        private void AtualizarCorLinha(int rowIndex)
        {
            if (rowIndex < 0 || rowIndex >= dataGridViewPagamentos.Rows.Count) return;
            var row = dataGridViewPagamentos.Rows[rowIndex];
            if (row.IsNewRow) return;

            bool pago = row.Cells["Pago"].Value != null && (bool)row.Cells["Pago"].Value;
            bool temValor = row.Cells["Valor"].Value != null && decimal.TryParse(row.Cells["Valor"].Value.ToString(), out decimal valorTemp) && valorTemp > 0;

            if (pago)
                row.DefaultCellStyle.BackColor = Color.LightGreen;
            else if (temValor && !pago)
                row.DefaultCellStyle.BackColor = Color.LightCoral;
            else
                row.DefaultCellStyle.BackColor = Color.White;

            // Mantém texto legível
            row.DefaultCellStyle.ForeColor = Color.Black;
        }

        private void dataGridViewPagamentos_CellFormatting(object sender, DataGridViewCellFormattingEventArgs e)
        {
            var coluna = dataGridViewPagamentos.Columns[e.ColumnIndex].Name;

            // Formata DataPagamento
            if (coluna == "DataPagamento" && e.Value != null)
            {
                if (DateTime.TryParse(e.Value.ToString(), out DateTime data))
                {
                    e.Value = data.ToString("dd/MM/yyyy");
                    e.FormattingApplied = true;
                }
            }

            // Formata Valor como moeda
            if (coluna == "Valor" && e.Value != null)
            {
                if (decimal.TryParse(e.Value.ToString(), out decimal valor))
                {
                    e.Value = valor.ToString("C2", new System.Globalization.CultureInfo("pt-BR"));
                    e.FormattingApplied = true;
                }
            }
        }

        private void dataGridViewPagamentos_EditingControlShowing(object sender, DataGridViewEditingControlShowingEventArgs e)
        {
            e.Control.PreviewKeyDown -= PagamentosEditingControl_PreviewKeyDown;
            e.Control.PreviewKeyDown += PagamentosEditingControl_PreviewKeyDown;


            // Remove handlers antigos para evitar duplicação
            e.Control.KeyPress -= MaskedDate_KeyPress;

            // Aplica apenas na coluna de DataPagamento
            if (dataGridViewPagamentos.CurrentCell.OwningColumn.Name == "DataPagamento")
            {
                TextBox tb = e.Control as TextBox;
                if (tb != null)
                {
                    tb.KeyPress += MaskedDate_KeyPress;
                }
            }
        }

        private void MaskedDate_KeyPress(object sender, KeyPressEventArgs e)
        {
            // Apenas números e backspace são permitidos
            if (!char.IsControl(e.KeyChar) && !char.IsDigit(e.KeyChar))
            {
                e.Handled = true;
                return;
            }

            TextBox tb = sender as TextBox;
            if (tb == null) return;

            // Se for backspace, deixa remover normalmente
            if (e.KeyChar == (char)Keys.Back)
                return;

            // Insere a barra "/" automaticamente nos lugares corretos
            string texto = tb.Text.Replace("/", "");

            if (texto.Length == 2 || texto.Length == 4)
                tb.Text += "/";

            // Move o cursor para o final
            tb.SelectionStart = tb.Text.Length;
        }

        private void PagamentosEditingControl_PreviewKeyDown(object sender, PreviewKeyDownEventArgs e)
        {
            if (e.KeyCode != Keys.Enter) return;

            var dgv = dataGridViewPagamentos;
            if (dgv.CurrentCell == null) return;

            e.IsInputKey = true;
            dgv.EndEdit();

            string colunaAtual = dgv.CurrentCell.OwningColumn.Name;
            int linhaAtual = dgv.CurrentCell.RowIndex;

            switch (colunaAtual)
            {
                case "FormaPagamento":
                    NavigateToPagamentoColumn(dgv, linhaAtual, "DataPagamento");
                    break;

                case "DataPagamento":
                    NavigateToPagamentoColumn(dgv, linhaAtual, "Valor");
                    break;

                case "Valor":
                    NavigateToPagamentoColumn(dgv, linhaAtual, "Pago");
                    break;
            }
        }

        private void NavigateToPagamentoColumn(DataGridView dgv, int row, string columnName)
        {
            BeginInvoke((Action)(() =>
            {
                if (!dgv.Columns.Contains(columnName)) return;

                int colIndex = dgv.Columns[columnName].Index;
                if (row < dgv.Rows.Count)
                {
                    dgv.CurrentCell = dgv.Rows[row].Cells[colIndex];
                    dgv.BeginEdit(true);
                }
            }));
        }

        private void dataGridViewPagamentos_KeyDown(object sender, KeyEventArgs e)
        {
            var dgv = dataGridViewPagamentos;

            if (e.KeyCode == Keys.Enter)
            {
                e.Handled = true;
                e.SuppressKeyPress = true;

                if (dgv.CurrentCell == null) return;

                var coluna = dgv.CurrentCell.OwningColumn.Name;
                int linhaAtual = dgv.CurrentCell.RowIndex;

                // ENTER na última coluna -> próxima linha
                if (coluna == "Pago")
                {
                    int proximaLinha = linhaAtual + 1;
                    if (proximaLinha >= dgv.Rows.Count) return; // DataGrid cria automaticamente

                    NavigateToPagamentoColumn(dgv, proximaLinha, "FormaPagamento");
                }
            }

            // SPACE para alternar o check
            if (e.KeyCode == Keys.Space && dgv.CurrentCell != null && dgv.CurrentCell.OwningColumn.Name == "Pago")
            {
                e.Handled = true;
                var cell = dgv.CurrentCell as DataGridViewCheckBoxCell;

                if (cell != null)
                {
                    bool atual = cell.Value != null && (bool)cell.Value;
                    cell.Value = !atual;
                    dgv.EndEdit();
                    AtualizarSaldo();
                }
            }
        }

        // Preenche data automaticamente quando a célula recebe foco
        private void dataGridViewPagamentos_CellEnter(object sender, DataGridViewCellEventArgs e)
        {
            var dgv = dataGridViewPagamentos;

            if (dgv.Rows[e.RowIndex].IsNewRow)
            {
                var row = dgv.Rows[e.RowIndex];

                // Preenche valores padrão apenas quando a linha é nova
                row.Cells["FormaPagamento"].Value ??= "DINHEIRO";
                row.Cells["DataPagamento"].Value ??= DateTime.Today;
                row.Cells["Valor"].Value ??= decimal.TryParse(designTextBoxSaldoPedido.Text, out decimal saldoAtual) ? saldoAtual : 0m;
                row.Cells["Pago"].Value ??= false;
            }
        }
        private void dataGridViewPagamentos_RowPostPaint(object sender, DataGridViewRowPostPaintEventArgs e)
        {
            if (dataGridViewPagamentos.Rows[e.RowIndex].IsNewRow)
                return;

            // Número da linha (começa em 1)
            string numeroLinha = (e.RowIndex + 1).ToString();

            using (SolidBrush brush = new SolidBrush(Color.Black))
            {
                StringFormat format = new StringFormat()
                {
                    Alignment = StringAlignment.Center,      // Centraliza horizontalmente
                    LineAlignment = StringAlignment.Center   // Centraliza verticalmente
                };

                // Desenha o número no cabeçalho da linha (lateral esquerda)
                e.Graphics.DrawString(
                    numeroLinha,
                    dataGridViewPagamentos.Font,
                    brush,
                    e.RowBounds.Left + (dataGridViewPagamentos.RowHeadersWidth / 2),
                    e.RowBounds.Top + (e.RowBounds.Height / 2),
                    format
                );
            }
        }

        #endregion

        #region Impressão de Pedido

        /// <summary>
        /// Coleta todos os dados do formulário e monta o objeto para impressão
        /// </summary>
        private DadosPedidoImpressao ObterDadosParaImpressao()
        {
            var dados = new DadosPedidoImpressao
            {
                // ===== DADOS DO PEDIDO =====
                NumeroPedido = _pedidoId ?? 0,
                DataPedido = dateTimePickerDataPedido.Value,
                DataEntrega = dateTimePickerEntrega.Value,
                DataRetirada = dateTimePickerRetirada.Value,
                Observacoes = designTextBoxDescricao.Text,

                // ===== DADOS DO CLIENTE =====
                ClienteId = int.TryParse(textBoxIDCliente.Text, out int cliId) ? cliId : 0,
                NomeCliente = designTextBoxNomeCliente.Text,
                DocumentoCliente = designTextBoxDocumentoCliente.Text,
                ContatoNome = designTextBoxContato.Text,
                ContatoNumero = FormatarTelefone(designTextBoxNumeroContato.Text),

                // ===== VALORES ===== (ESSES DEVEM ESTAR AQUI DENTRO)
                SubTotal = decimal.TryParse(designTextBoxSubTotal.Text, out decimal sub) ? sub : 0,
                Acrescimo = decimal.TryParse(designTextBoxAcrescimo.Text, out decimal acr) ? acr : 0,
                Desconto = decimal.TryParse(designTextBoxDesconto.Text, out decimal desc) ? desc : 0,
                ValorQuebra = decimal.TryParse(designTextBoxTotalValorQuebra.Text, out decimal quebra) ? quebra : 0,
                ValorTotal = decimal.TryParse(designTextBoxValorTotal.Text, out decimal total) ? total : 0,
                SaldoPedido = decimal.TryParse(designTextBoxSaldoPedido.Text, out decimal saldo) ? saldo : 0,

                // ===== INFORMAÇÕES EXTRAS =====
                TotalGastoCliente = decimal.TryParse(designTextBoxTotalGasto.Text, out decimal gasto) ? gasto : 0,
                SaldoCliente = decimal.TryParse(designTextBoxSaldoCliente.Text, out decimal saldoCli) ? saldoCli : 0,
                IDsSaldoCliente = designTextBoxIDSaldo.Text
            }; // ← A CHAVE FECHA AQUI, DEPOIS DE TODOS OS CAMPOS!

            // ===== BUSCA ENDEREÇO DO BANCO (FORA DA INICIALIZAÇÃO) =====
            if (int.TryParse(textBoxIDCliente.Text, out int clienteId) && clienteId > 0)
            {
                var cliente = _db.Clientes.FirstOrDefault(c => c.ID == clienteId);

                if (cliente != null)
                {
                    dados.EnderecoRua = cliente.Rua;
                    dados.EnderecoNumero = cliente.Numero;
                    dados.Bairro = cliente.Bairro;
                    dados.Complemento = cliente.Complemento;
                    dados.CEP = cliente.CEP;
                    dados.Cidade = cliente.Cidade;
                    dados.UF = cliente.Estado;
                }
            }
            // ===== OUTROS CONTATOS DO CLIENTE =====
            foreach (DataGridViewRow row in dataGridViewTelefones.Rows)
            {
                if (row.IsNewRow) continue;

                var nomeContato = row.Cells[0].Value?.ToString();
                var telefone = row.Cells[1].Value?.ToString();

                if (!string.IsNullOrWhiteSpace(nomeContato) && !string.IsNullOrWhiteSpace(telefone))
                {
                    dados.OutrosContatos.Add(new ContatoInfo
                    {
                        NomeContato = nomeContato,
                        Telefone = FormatarTelefone(telefone)
                    });
                }
            }

            // ===== PRODUTOS DO PEDIDO =====
            foreach (DataGridViewRow row in dataGridViewProdutosLocacao.Rows)
            {
                if (row.IsNewRow) continue;

                // Verifica se tem ProdutoID válido
                if (row.Cells["ProdutoID"].Value == null ||
                    !int.TryParse(row.Cells["ProdutoID"].Value.ToString(), out int prodId))
                    continue;

                dados.Itens.Add(new ItemPedidoImpressao
                {
                    ProdutoId = prodId,
                    DescricaoProduto = row.Cells["Produto"].Value?.ToString() ?? "",
                    Quantidade = int.TryParse(row.Cells["Quantidade"].Value?.ToString(), out int qtd) ? qtd : 0,
                    ValorUnitario = decimal.TryParse(row.Cells["ValorUnitario"].Value?.ToString(), out decimal vlr) ? vlr : 0,
                    ValorReposicao = decimal.TryParse(row.Cells["ValorReposicao"].Value?.ToString(), out decimal vlrRep) ? vlrRep : 0
                });
            }

            // ===== PAGAMENTOS =====
            foreach (DataGridViewRow row in dataGridViewPagamentos.Rows)
            {
                if (row.IsNewRow) continue;

                // Verifica se tem forma de pagamento
                var forma = row.Cells["FormaPagamento"].Value?.ToString();
                if (string.IsNullOrWhiteSpace(forma))
                    continue;

                dados.Pagamentos.Add(new PagamentoImpressao
                {
                    FormaPagamento = forma,
                    DataPagamento = row.Cells["DataPagamento"].Value is DateTime dt ? dt : DateTime.Today,
                    Valor = decimal.TryParse(row.Cells["Valor"].Value?.ToString(), out decimal valor) ? valor : 0,
                    Pago = row.Cells["Pago"].Value is bool pago && pago
                });
            }

            return dados;
        }

        /// <summary>
        /// Visualiza o PDF do pedido (abre no visualizador padrão)
        /// </summary>
        private void VisualizarPDF()
        {
            try
            {
                // Validações básicas
                bool isOrcamento = string.IsNullOrWhiteSpace(designTextBoxNomeCliente.Text);

                if (isOrcamento)
                {
                    var confirmar = MessageBox.Show(
                        "Nenhum cliente selecionado.\nDeseja gerar um ORÇAMENTO?",
                        "Orçamento",
                        MessageBoxButtons.YesNo,
                        MessageBoxIcon.Question);

                    if (confirmar == DialogResult.No) return;
                }

                if (!dataGridViewProdutosLocacao.Rows.Cast<DataGridViewRow>()
                    .Any(r => !r.IsNewRow && r.Cells["ProdutoID"].Value != null))
                {
                    MessageBox.Show("Adicione ao menos um produto antes de gerar o PDF.",
                        "Produtos obrigatórios", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                // Coleta os dados
                var dados = ObterDadosParaImpressao();
                dados.IsOrcamento = isOrcamento;

                // Gera e visualiza
                PedidoImpressaoService.VisualizarPDF(dados);

                MessageBox.Show("PDF gerado com sucesso!\nO arquivo foi aberto no visualizador padrão.",
                    "Sucesso", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Erro ao gerar PDF:\n{ex.Message}",
                    "Erro", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        /// <summary>
        /// Salva o PDF em um local escolhido pelo usuário
        /// </summary>
        private void SalvarPDF()
        {
            try
            {
                // Validações básicas
                if (string.IsNullOrWhiteSpace(designTextBoxNomeCliente.Text))
                {
                    MessageBox.Show("Selecione um cliente antes de salvar o PDF.",
                        "Cliente obrigatório", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                if (!dataGridViewProdutosLocacao.Rows.Cast<DataGridViewRow>()
                    .Any(r => !r.IsNewRow && r.Cells["ProdutoID"].Value != null))
                {
                    MessageBox.Show("Adicione ao menos um produto antes de salvar o PDF.",
                        "Produtos obrigatórios", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                // Coleta os dados
                var dados = ObterDadosParaImpressao();

                // Salva com diálogo
                if (PedidoImpressaoService.SalvarPDFComDialogo(dados, out string caminhoSalvo))
                {
                    MessageBox.Show($"PDF salvo com sucesso em:\n{caminhoSalvo}",
                        "Sucesso", MessageBoxButtons.OK, MessageBoxIcon.Information);

                    // Pergunta se quer abrir
                    var resultado = MessageBox.Show("Deseja abrir o arquivo agora?",
                        "Abrir PDF", MessageBoxButtons.YesNo, MessageBoxIcon.Question);

                    if (resultado == DialogResult.Yes)
                    {
                        System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo
                        {
                            FileName = caminhoSalvo,
                            UseShellExecute = true
                        });
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Erro ao salvar PDF:\n{ex.Message}",
                    "Erro", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        // ===================================================================
        // EVENTOS DOS BOTÕES (você vai adicionar esses botões no Designer)
        // ===================================================================

        private void designButtonVisualizarPDF_Click(object sender, EventArgs e)
        {
            VisualizarPDF();
        }

        private void designButtonSalvarPDF_Click(object sender, EventArgs e)
        {
            SalvarPDF();
        }

        #endregion

        #region Botoes Finais
        //Logica do botão para finalizar um pedido
        private void designButtonFinalizarPedido_Click(object sender, EventArgs e)
        {
            if (!ValidarProdutosDuplicados()) return;

            try
            {
                SalvarPedido();
            }
            catch (Exception ex)
            {
                DescartarAlteracoesPendentes();
                MessageBox.Show($"Erro ao salvar o pedido:\n{ex.Message}\n\n{ex.InnerException?.Message}",
                    "Erro", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void SalvarPedido()
        {
            if (string.IsNullOrWhiteSpace(textBoxIDCliente.Text))
            {
                MessageBox.Show("Selecione um cliente antes de finalizar o pedido.", "Cliente obrigatório", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (!int.TryParse(textBoxIDCliente.Text, out int clienteId))
            {
                MessageBox.Show("ID do cliente inválido.");
                return;
            }

            decimal.TryParse(designTextBoxValorTotal.Text, out decimal totalPedido);
            decimal.TryParse(designTextBoxSaldoPedido.Text, out decimal saldoPedido);

            var dataPedido = dateTimePickerDataPedido.Value.Date;
            var dataEntrega = dateTimePickerEntrega.Value.Date;
            var dataRetirada = dateTimePickerRetirada.Value.Date;

            var db = _db;
            Pedido pedido;

            //========== EDITAR PEDIDO EXISTENTE ==========
            if (_pedidoId.HasValue)
            {
                pedido = db.Pedidos.Include(p => p.Produtos).FirstOrDefault(p => p.ID == _pedidoId.Value);
                if (pedido == null) { MessageBox.Show("Pedido não encontrado."); return; }

                DateTime dataOriginal = pedido.DataPedido.Date;
                bool dataMudou = dataOriginal != dataPedido;

                pedido.ClienteId = clienteId;
                pedido.DataPedido = dataPedido;
                pedido.DataEntrega = dataEntrega;
                pedido.DataRetirada = dataRetirada;
                pedido.Observacoes = designTextBoxDescricao.Text;
                pedido.ContatoNome = designTextBoxContato.Text;
                pedido.ContatoNumero = designTextBoxNumeroContato.Text;
                decimal.TryParse(designTextBoxAcrescimo.Text, out decimal acrescimo);
                decimal.TryParse(designTextBoxDesconto.Text, out decimal desconto);

                pedido.Acrescimo = acrescimo;
                pedido.Desconto = desconto;

                var produtosExistentes = pedido.Produtos.ToList();
                var produtosExistentesBackup = produtosExistentes.ToList(); // cópia para limpar saldos antigos

                foreach (DataGridViewRow row in dataGridViewProdutosLocacao.Rows)
                {
                    if (row.IsNewRow) continue;

                    int produtoId = Convert.ToInt32(row.Cells["ProdutoID"].Value);
                    int quantidadeNova = Convert.ToInt32(row.Cells["Quantidade"].Value);
                    decimal valorUnitario = Convert.ToDecimal(row.Cells["ValorUnitario"].Value);

                    var itemExistente = produtosExistentesBackup.FirstOrDefault(x => x.ProdutoId == produtoId);

                    if (dataMudou)
                    {
                        // LIBERA na data original
                        int quantidadeAntiga = itemExistente?.Quantidade ?? 0;
                        var saldoAntigo = db.SaldosPorData.FirstOrDefault(
                            s => s.ProdutoId == produtoId && s.Data.Date == dataOriginal);

                        if (saldoAntigo != null)
                        {
                            saldoAntigo.QuantidadeReservada -= quantidadeAntiga;
                            if (saldoAntigo.QuantidadeReservada <= 0)
                                db.SaldosPorData.Remove(saldoAntigo);
                        }

                        // RESERVA na data nova do zero
                        var saldoNovo = db.SaldosPorData.FirstOrDefault(
                            s => s.ProdutoId == produtoId && s.Data.Date == dataPedido);

                        if (saldoNovo != null)
                            saldoNovo.QuantidadeReservada += quantidadeNova;
                        else
                            db.SaldosPorData.Add(new SaldoEstoqueData
                            {
                                ProdutoId = produtoId,
                                Data = dataPedido,
                                QuantidadeReservada = quantidadeNova
                            });
                    }
                    else
                    {
                        // DATA NÃO MUDOU — lógica original de diferença continua igual
                        int quantidadeAntiga = ObterQuantidadeOriginalPedido(produtoId);
                        int diferenca = quantidadeNova - quantidadeAntiga;

                        var saldoAtual = db.SaldosPorData.FirstOrDefault(
                            s => s.ProdutoId == produtoId && s.Data.Date == dataPedido);

                        if (saldoAtual != null)
                            saldoAtual.QuantidadeReservada += diferenca;
                        else
                            db.SaldosPorData.Add(new SaldoEstoqueData
                            {
                                ProdutoId = produtoId,
                                Data = dataPedido,
                                QuantidadeReservada = quantidadeNova
                            });
                        AjustarReservaComponentes(produtoId, quantidadeNova, itemExistente?.Quantidade ?? 0, dataPedido);
                    }

                    if (itemExistente != null)
                    {
                        itemExistente.Quantidade = quantidadeNova;
                        itemExistente.ValorUnitario = valorUnitario;
                        produtosExistentes.Remove(itemExistente);
                    }
                    else
                    {
                        db.ProdutosPedidos.Add(new ProdutoPedido
                        {
                            PedidoId = pedido.ID,
                            ProdutoId = produtoId,
                            Quantidade = quantidadeNova,
                            ValorUnitario = valorUnitario
                        });
                    }
                }

                foreach (var itemRemovido in produtosExistentes)
                {
                    var saldoRemovido = db.SaldosPorData.FirstOrDefault(
                        s => s.ProdutoId == itemRemovido.ProdutoId && s.Data.Date == dataPedido);
                    if (saldoRemovido != null)
                        saldoRemovido.QuantidadeReservada -= itemRemovido.Quantidade;

                    db.ProdutosPedidos.Remove(itemRemovido);
                }


                // PAGAMENTOS

                var pagamentosExistentes = db.Pagamentos
             .Where(p => p.PedidoId == pedido.ID)
             .ToList();

                var idsMantidos = new List<int>();

                foreach (DataGridViewRow row in dataGridViewPagamentos.Rows)
                {
                    if (row.IsNewRow) continue;

                    // ========== VERIFICA SE FOI PAGO ==========
                    bool pago = row.Cells["Pago"].Value is bool b && b == true;

                    // ========== FORMA DE PAGAMENTO PADRÃO ==========
                    string forma = row.Cells["FormaPagamento"].Value?.ToString();

                    if (string.IsNullOrWhiteSpace(forma))
                    {
                        forma = "DINHEIRO";
                        row.Cells["FormaPagamento"].Value = "DINHEIRO";
                    }

                    // Data e Valor: usa defaults se não preenchido; valida obrigatoriedade só se pago
                    DateTime.TryParse(row.Cells["DataPagamento"].Value?.ToString(), out DateTime dataPag);
                    if (dataPag == default) dataPag = DateTime.Today;

                    decimal.TryParse(row.Cells["Valor"].Value?.ToString(), out decimal valor);

                    if (pago && valor <= 0)
                    {
                        MessageBox.Show("Informe o VALOR do pagamento.", "Atenção", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        return;
                    }

                    // ========== VERIFICA SE É EXISTENTE OU NOVO ==========
                    int pagamentoId = 0;
                    if (row.Cells["PagamentoId"].Value != null)
                        int.TryParse(row.Cells["PagamentoId"].Value.ToString(), out pagamentoId);

                    if (pagamentoId > 0) // ATUALIZAR EXISTENTE
                    {
                        var pagExistente = pagamentosExistentes.FirstOrDefault(p => p.Id == pagamentoId);
                        if (pagExistente != null)
                        {
                            pagExistente.FormaPagamento = forma;
                            pagExistente.DataPagamento = dataPag;
                            pagExistente.Valor = valor;
                            pagExistente.Pago = pago;

                            idsMantidos.Add(pagamentoId);
                        }
                    }
                    else // ADICIONAR NOVO
                    {
                        db.Pagamentos.Add(new Pagamento
                        {
                            PedidoId = pedido.ID,
                            FormaPagamento = forma,
                            DataPagamento = dataPag,
                            Valor = valor,
                            Pago = pago
                        });
                    }
                }

                // Remove pagamentos que foram deletados do grid
                foreach (var pagRemover in pagamentosExistentes)
                {
                    if (!idsMantidos.Contains(pagRemover.Id))
                    {
                        db.Pagamentos.Remove(pagRemover);
                    }
                }
                db.SaveChanges();
                _quantidadesOriginais = pedido.Produtos
                .ToDictionary(pp => pp.ProdutoId, pp => pp.Quantidade);
                AtualizarTotais(); // garante que designTextBoxSaldoPedido reflita só pagamentos com Pago=true

                if (decimal.TryParse(designTextBoxSaldoPedido.Text, out decimal saldoEdicao))
                {
                    var saldoExistente = db.SaldoPedidos.FirstOrDefault(s => s.PedidoId == pedido.ID);

                    if (saldoEdicao > 0)
                    {
                        if (saldoExistente != null)
                            saldoExistente.Saldo = saldoEdicao;
                        else
                            db.SaldoPedidos.Add(new SaldoPedido
                            {
                                PedidoId = pedido.ID,
                                ClienteId = pedido.ClienteId,
                                Saldo = saldoEdicao
                            });
                    }
                    else if (saldoExistente != null)
                    {
                        db.SaldoPedidos.Remove(saldoExistente);
                    }

                    db.SaveChanges();
                }

                MessageBox.Show("Pedido salvo com sucesso!", "Sucesso", MessageBoxButtons.OK, MessageBoxIcon.Information);
                CarregarSaldoDoCliente();
                AtualizarTotais();
            }
            //========== NOVO PEDIDO ==========
            else
            {
                var listaProdutos = new List<ProdutoPedido>();

                foreach (DataGridViewRow row in dataGridViewProdutosLocacao.Rows)
                {
                    if (row.IsNewRow) continue;

                    // CORREÇÃO: validação segura do ProdutoID
                    var cellProdutoId = row.Cells["ProdutoID"].Value;
                    if (cellProdutoId == null || !int.TryParse(cellProdutoId.ToString(), out int produtoId) || produtoId <= 0)
                        continue;

                    if (!int.TryParse(row.Cells["Quantidade"].Value?.ToString(), out int quantidade) || quantidade <= 0)
                        continue;

                    if (!decimal.TryParse(row.Cells["ValorUnitario"].Value?.ToString(), out decimal valorUnitario))
                        continue;

                    int estoqueDisponivel = CalcularEstoqueDisponivel(produtoId, dataPedido);
                    if (quantidade > estoqueDisponivel)
                    {
                        MessageBox.Show(
                            $"Atenção: o produto {row.Cells["Produto"].Value} tem apenas {estoqueDisponivel} unidade(s) disponível para esta data.",
                            "Estoque insuficiente", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    }

                    listaProdutos.Add(new ProdutoPedido
                    {
                        ProdutoId = produtoId,
                        Quantidade = quantidade,
                        ValorUnitario = valorUnitario
                    });

                    db.SaldosPorData.Add(new SaldoEstoqueData
                    {
                        ProdutoId = produtoId,
                        Data = dataPedido,
                        QuantidadeReservada = quantidade
                    });
                    AjustarReservaComponentes(produtoId, quantidade, 0, dataPedido);
                }

                decimal.TryParse(designTextBoxAcrescimo.Text, out decimal acrescimo);
                decimal.TryParse(designTextBoxDesconto.Text, out decimal desconto);

                pedido = new Pedido
                {
                    ClienteId = clienteId,
                    DataPedido = dataPedido,
                    DataEntrega = dataEntrega,
                    DataRetirada = dataRetirada,
                    Observacoes = designTextBoxDescricao.Text,
                    ContatoNome = designTextBoxContato.Text,
                    ContatoNumero = designTextBoxNumeroContato.Text,
                    Acrescimo = acrescimo,
                    Desconto = desconto,
                    Produtos = listaProdutos
                };
                db.Pedidos.Add(pedido);

                foreach (DataGridViewRow row in dataGridViewPagamentos.Rows)
                {
                    if (row.IsNewRow) continue;

                    // ========== VERIFICA SE FOI PAGO ==========
                    bool pago = row.Cells["Pago"].Value is bool b && b == true;

                    // ========== FORMA DE PAGAMENTO PADRÃO ==========
                    string forma = row.Cells["FormaPagamento"].Value?.ToString();
                    if (string.IsNullOrWhiteSpace(forma))
                    {
                        forma = "DINHEIRO";
                        row.Cells["FormaPagamento"].Value = "DINHEIRO";
                    }

                    // Data e Valor: usa defaults se não preenchido; valida obrigatoriedade só se pago
                    DateTime.TryParse(row.Cells["DataPagamento"].Value?.ToString(), out DateTime dataPag);
                    if (dataPag == default) dataPag = DateTime.Today;

                    decimal.TryParse(row.Cells["Valor"].Value?.ToString(), out decimal valor);

                    if (pago && valor <= 0)
                    {
                        MessageBox.Show("Informe o VALOR do pagamento.", "Atenção", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        return;
                    }

                    // ========== CRIA PAGAMENTO NOVO ==========
                    var pagamento = new Pagamento
                    {
                        Pedido = pedido,
                        FormaPagamento = forma,
                        DataPagamento = dataPag,
                        Valor = valor,
                        Pago = pago  // ← valor real do checkbox
                    };

                    db.Pagamentos.Add(pagamento);
                }

                db.SaveChanges();
                _pedidoId = pedido.ID;
                designTextBoxIDPedido.Text = pedido.ID.ToString();
                this.Text = "pedido.ID";
                _quantidadesOriginais = pedido.Produtos
                .ToDictionary(pp => pp.ProdutoId, pp => pp.Quantidade);

                foreach (DataGridViewRow row in dataGridViewProdutosLocacao.Rows)
                {
                    if (row.IsNewRow) continue;
                    if (!int.TryParse(row.Cells["ProdutoID"].Value?.ToString(), out int produtoId)) continue;

                    int estoqueAtualizado = CalcularEstoqueDisponivel(produtoId, dataPedido);
                    row.Cells["Estoque"].Value = estoqueAtualizado;
                }

                if (decimal.TryParse(designTextBoxSaldoPedido.Text, out decimal saldo))
                {
                    var saldoExistente = db.SaldoPedidos
                        .FirstOrDefault(s => s.PedidoId == pedido.ID);

                    if (saldoExistente == null)
                    {
                        // Pedido novo COM saldo
                        if (saldo > 0)
                        {
                            db.SaldoPedidos.Add(new SaldoPedido
                            {
                                PedidoId = pedido.ID,
                                ClienteId = pedido.ClienteId,
                                Saldo = saldo
                            });
                        }
                    }
                    else
                    {
                        // Atualização do pedido existente
                        if (saldo > 0)
                        {
                            saldoExistente.Saldo = saldo;
                        }
                        else
                        {
                            // Saldo zerado → remover o registro
                            db.SaldoPedidos.Remove(saldoExistente);
                        }
                    }

                    db.SaveChanges();
                }
                MessageBox.Show("Pedido salvo com sucesso!", "Sucesso", MessageBoxButtons.OK, MessageBoxIcon.Information);
                CarregarSaldoDoCliente();
                AtualizarTotais();

            }

        }

        private void designButtonQuebra_Click(object sender, EventArgs e)
        {
            if (_pedidoId == null)
            {
                MessageBox.Show("Pedido não identificado.");
                return;
            }

            var db = _db;

            // Verifica se já houve baixa para este pedido
            bool baixaJaRealizada = db.PerdaProdutos.Any(p => p.PedidoId == _pedidoId);

            if (baixaJaRealizada)
            {
                var resultado = MessageBox.Show(
                    "Este pedido já realizou a baixa de produtos, deseja realizar novamente?",
                    "Confirmação",
                    MessageBoxButtons.YesNo,
                    MessageBoxIcon.Question);

                if (resultado == DialogResult.No)
                    return;
            }
            var produtosParaQuebra = dataGridViewProdutosLocacao.Rows
    .Cast<DataGridViewRow>()
    .Where(r => !r.IsNewRow)
    .Select(r => new ProdutoQuebra
    {
        ProdutoId = Convert.ToInt32(r.Cells["ProdutoId"].Value),
        Nome = r.Cells["Produto"].Value.ToString(),
        Quantidade = Convert.ToInt32(r.Cells["Quantidade"].Value),
        ValorReposicao = Convert.ToDecimal(r.Cells["ValorReposicao"].Value),
        QuantidadeQuebrada = 0
    }).ToList();

            using var formQuebra = new QuebraProdutoForm(db, produtosParaQuebra, _pedidoId.Value);
            formQuebra.ShowDialog();

            // Se o usuário clicou OK no form, marca que houve baixa
            if (formQuebra.DialogResult == DialogResult.OK)
            {
                designTextBoxTotalValorQuebra.Text = formQuebra.TotalValorQuebra.ToString("C2");
                baixaRealizada = true;
                AtualizarTotais();
             
            }

        }
        private void designButtonCancelarPedido_Click(object sender, EventArgs e)
        {
            if (!_pedidoId.HasValue)
            {
                MessageBox.Show("Este pedido ainda não foi salvo. Feche o formulário para descartar.",
                    "Atenção", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            var confirmacao = MessageBox.Show(
                $"Tem certeza que deseja CANCELAR o pedido Nº {_pedidoId.Value}?\n\n" +
                "Isso irá:\n" +
                "• Liberar todos os produtos reservados na data\n" +
                "• Marcar o pedido como CANCELADO\n\n" +
                "O histórico do pedido será mantido.",
                "Cancelar Pedido",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Warning);

            if (confirmacao == DialogResult.No)
                return;

            try
            {
                var db = _db;

                var pedido = db.Pedidos
                    .Include(p => p.Produtos)
                    .FirstOrDefault(p => p.ID == _pedidoId.Value);

                if (pedido == null)
                {
                    MessageBox.Show("Pedido não encontrado.", "Erro", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return;
                }

                // Verifica se já está cancelado
                if (pedido.Status == "CANCELADO")
                {
                    MessageBox.Show("Este pedido já está cancelado.", "Atenção", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                var dataPedido = pedido.DataPedido.Date;

                // 1. Libera os produtos reservados na data
                foreach (var item in pedido.Produtos)
                {
                    var saldo = db.SaldosPorData
                        .FirstOrDefault(s => s.ProdutoId == item.ProdutoId && s.Data.Date == dataPedido);

                    if (saldo != null)
                    {
                        saldo.QuantidadeReservada -= item.Quantidade;

                        if (saldo.QuantidadeReservada <= 0)
                            db.SaldosPorData.Remove(saldo);
                    }
                    AjustarReservaComponentes(item.ProdutoId, 0, item.Quantidade, dataPedido);
                }

                // 2. Remove o saldo de crédito do cliente gerado por este pedido
                var saldoPedido = db.SaldoPedidos
                    .FirstOrDefault(s => s.PedidoId == _pedidoId.Value);
                if (saldoPedido != null)
                    db.SaldoPedidos.Remove(saldoPedido);

                // 3. Marca o pedido como cancelado
                pedido.Status = "CANCELADO";

                db.SaveChanges();

                // Atualiza visual do formulário
                AtualizarVisualCancelado();

                MessageBox.Show($"Pedido #{_pedidoId.Value} cancelado com sucesso!\nOs produtos foram liberados.",
                    "Pedido Cancelado", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Erro ao cancelar pedido:\n{ex.Message}",
                    "Erro", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
        private void AtualizarVisualCancelado()
        {
            designButtonCancelarPedido.Enabled = false;
            designButtonFinalizarPedido.Enabled = false;
            designButtonQuebra.Enabled = false;
            this.BackColor = Color.MistyRose;
        }

        #endregion

        private async void designButtonEmitirNota_Click(object sender, EventArgs e)
        {
            if (!_pedidoId.HasValue)
            {
                MessageBox.Show("Salve o pedido antes de emitir a nota fiscal.",
                    "Atenção", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (string.IsNullOrWhiteSpace(designTextBoxNomeCliente.Text))
            {
                MessageBox.Show("Selecione um cliente antes de emitir a nota.",
                    "Atenção", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            try
            {
                var reciboService = new ReciboGeradoService(_db);

                // ── Já existe recibo para este pedido? ─────────────────────────
                var reciboExistente = await reciboService.BuscarPorPedidoAsync(_pedidoId.Value);

                if (reciboExistente != null)
                {
                    var confirmar = MessageBox.Show(
                        $"Este pedido já possui a Nota Fiscal Nº {reciboExistente.Id:D6} " +
                        $"emitida em {reciboExistente.DataEmissao:dd/MM/yyyy HH:mm}.\n\n" +
                        "Deseja visualizá-la?",
                        "Nota já emitida",
                        MessageBoxButtons.YesNo,
                        MessageBoxIcon.Information);

                    if (confirmar == DialogResult.Yes)
                    {
                        var dadosExistente = ReciboGeradoService.ConverterParaDadosNota(reciboExistente);
                        NotaFiscalServicoService.VisualizarPDF(dadosExistente);
                    }

                    return;
                }

                // ── Primeira emissão ───────────────────────────────────────────
                string descricaoPadrao =
                    $"Valor referente a locação de materiais conforme pedido N° {_pedidoId}"; 
                    

                using var formDesc = new DiscriminacaoServicoForm(descricaoPadrao);
                if (formDesc.ShowDialog(this) != DialogResult.OK)
                    return;

                string descricao = formDesc.Descricao;
                var dadosPedido = ObterDadosParaImpressao();

                // Salva no banco → Id gerado = número da nota
                var reciboParaSalvar = ReciboGeradoService.MontarParaSalvar(dadosPedido, descricao);
                int numeroNota = await reciboService.SalvarAsync(reciboParaSalvar);

                // Monta PDF com o número correto
                var dadosNota = NotaFiscalServicoService.MontarDados(dadosPedido, numeroNota, descricao);

                var opcao = MessageBox.Show(
                    "Deseja visualizar a nota antes de salvar?\n\nSim = Visualizar\nNão = Salvar direto",
                    "Emitir Nota Fiscal",
                    MessageBoxButtons.YesNoCancel,
                    MessageBoxIcon.Question);

                if (opcao == DialogResult.Cancel)
                    return;

                if (opcao == DialogResult.Yes)
                    NotaFiscalServicoService.VisualizarPDF(dadosNota);
                else
                {
                    if (NotaFiscalServicoService.SalvarComDialogo(dadosNota, out string caminho))
                        MessageBox.Show($"Nota fiscal Nº {numeroNota:D6} salva em:\n{caminho}",
                            "Sucesso", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Erro ao emitir nota fiscal:\n{ex.Message}",
                    "Erro", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void designButtonGerarContrato_Click(object sender, EventArgs e)
        {
            if (string.IsNullOrWhiteSpace(designTextBoxNomeCliente.Text))
            {
                MessageBox.Show("Selecione um cliente antes de gerar o contrato.",
                    "Cliente obrigatório", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            var dados = ObterDadosParaImpressao();

            var opcao = MessageBox.Show(
                "Deseja imprimir o contrato diretamente?\n\nSim = Imprimir\nNão = Visualizar PDF",
                "Gerar Contrato",
                MessageBoxButtons.YesNoCancel,
                MessageBoxIcon.Question);

            if (opcao == DialogResult.Cancel) return;

            if (opcao == DialogResult.Yes)
                ContratoLocacaoService.ImprimirDireto(dados);
            else
                ContratoLocacaoService.VisualizarPDF(dados);

        }
        private bool ValidarProdutosDuplicados()
        {
            var duplicados = dataGridViewProdutosLocacao.Rows
                .Cast<DataGridViewRow>()
                .Where(r => !r.IsNewRow
                         && int.TryParse(r.Cells["ProdutoID"].Value?.ToString(), out int id) && id > 0)
                .GroupBy(r => Convert.ToInt32(r.Cells["ProdutoID"].Value))
                .Where(g => g.Count() > 1)
                .ToList();

            if (!duplicados.Any()) return true;

            var nomes = string.Join("\n", duplicados.Select(g =>
                $"• {g.First().Cells["Produto"].Value} (linhas {string.Join(", ", g.Select(r => r.Index + 1))})"));

            MessageBox.Show(
                "Existem produtos repetidos no pedido:\n\n" + nomes +
                "\n\nSome as quantidades em uma única linha e remova as outras.",
                "Produto duplicado", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return false;
        }
        private void DescartarAlteracoesPendentes()
        {
            foreach (var entry in _db.ChangeTracker.Entries().ToList())
            {
                switch (entry.State)
                {
                    case EntityState.Added:
                        entry.State = EntityState.Detached;
                        break;
                    case EntityState.Modified:
                        entry.CurrentValues.SetValues(entry.OriginalValues);
                        entry.State = EntityState.Unchanged;
                        break;
                    case EntityState.Deleted:
                        entry.State = EntityState.Unchanged;
                        break;
                }
            }
        }
    }
}