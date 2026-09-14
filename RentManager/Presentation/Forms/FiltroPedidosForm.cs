using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using RentManager.AppServices.DTOs;
using RentManager.Data;
using RentManager.Data.Entities;
using RentManager.Presentation.Forms;
using RentManager.Utils;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace RentManager
{
    public partial class FiltroPedidosForm : Form
    {
        private readonly RentManagerDataBase _db;
        public FiltroPedidosForm(RentManagerDataBase db)
        {
            InitializeComponent();
            ConfigurarEstiloDataGrid();
            ConfigurarColunasPrevia();
            dataGridViewPedidos.RowPostPaint += dataGridViewPedidos_RowPostPaint;
            _db = db;
        }
        public event Action<int> PedidoSelecionado;
        private void FiltroPedidos_Load(object sender, EventArgs e)
        {
            dateTimePickerInicial.Value = DateTime.Today;
            dateTimePickerFinal.Value = DateTime.Today.AddDays(1);
            SistemaUpperCase.AplicarMaiusculo(this);
            designTextBoxID.Focus();
        }
        private void designButtonBuscar_Click(object sender, EventArgs e)
        {
            if (!string.IsNullOrWhiteSpace(designTextBoxNomeCliente.Text))
            {
                string filtroNome = designTextBoxNomeCliente.Text.Trim();

                var pedidosPorCliente = _db.Pedidos
                    .Where(p =>
                        (p.Cliente.Nome != null && p.Cliente.Nome.StartsWith(filtroNome)) ||
                        (p.Cliente is ClientePJ && ((ClientePJ)p.Cliente).RazaoSocial.StartsWith(filtroNome)))
                    .OrderByDescending(p => p.DataPedido)
                    .Select(p => new PedidoFiltroDTO
                    {
                        ID = p.ID,
                        DataPedido = p.DataPedido,
                        Cliente = p.Cliente.Nome != null
                            ? p.Cliente.Nome
                            : (p.Cliente is ClientePJ ? ((ClientePJ)p.Cliente).RazaoSocial : ""),
                        DataEntrega = p.DataEntrega,
                        DataRetirada = p.DataRetirada
                    })
                    .ToList();

                dataGridViewPedidos.AutoGenerateColumns = false;
                dataGridViewPedidos.DataSource = pedidosPorCliente;
                return;
            }

            if (!string.IsNullOrWhiteSpace(designTextBoxID.Text))
            {
                if (int.TryParse(designTextBoxID.Text, out int idProcurado))
                {
                    var pedido = _db.Pedidos
                        .Where(p => p.ID == idProcurado)
                        .Select(p => new PedidoFiltroDTO
                        {
                            ID = p.ID,
                            DataPedido = p.DataPedido,
                            Cliente = p.Cliente.Nome != null
                            ? p.Cliente.Nome
                            : (p.Cliente is ClientePJ ? ((ClientePJ)p.Cliente).RazaoSocial : ""),
                            DataEntrega = p.DataEntrega,
                            DataRetirada = p.DataRetirada
                        })
                        .ToList();

                    dataGridViewPedidos.AutoGenerateColumns = false;
                    dataGridViewPedidos.DataSource = pedido;
                    return;
                }
                else
                {
                    MessageBox.Show("ID inválido!", "Aviso", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }
            }
            DateTime dataInicial = dateTimePickerInicial.Value.Date;
            DateTime dataFinal = dateTimePickerFinal.Value.Date;
            DateTime dataFinalInclusiva = dataFinal.AddDays(1);



            var pedidos = _db.Pedidos
                .Where(p => p.DataPedido >= dataInicial && p.DataPedido < dataFinalInclusiva)
                .Select(p => new PedidoFiltroDTO
                {
                    ID = p.ID,
                    DataPedido = p.DataPedido,
                    Cliente = p.Cliente.Nome != null
                    ? p.Cliente.Nome
                    : (p.Cliente is ClientePJ ? ((ClientePJ)p.Cliente).RazaoSocial : ""),
                    DataEntrega = p.DataEntrega,
                    DataRetirada = p.DataRetirada
                })
                .ToList();

            dataGridViewPedidos.AutoGenerateColumns = false;
            dataGridViewPedidos.DataSource = pedidos;

        }


        private void ConfigurarEstiloDataGrid()
        {
            dataGridViewPedidos.AllowUserToAddRows = false;
            dataGridViewPedidos.AllowUserToDeleteRows = false;
            dataGridViewPedidos.ReadOnly = true;
            dataGridViewPedidos.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            dataGridViewPedidos.MultiSelect = false;
            dataGridViewPedidos.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
        }

        private void dataGridViewPedidos_RowPostPaint(object sender, DataGridViewRowPostPaintEventArgs e)
        {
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
                    dataGridViewPedidos.Font,
                    brush,
                    e.RowBounds.Left + (dataGridViewPedidos.RowHeadersWidth / 2),
                    e.RowBounds.Top + (e.RowBounds.Height / 2),
                    format
                );
            }
        }

        private void dataGridViewPedidos_CellDoubleClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0) return;

            var row = dataGridViewPedidos.Rows[e.RowIndex];
            if (row.Cells["ID"].Value == null) return;

            int pedidoId = Convert.ToInt32(row.Cells["ID"].Value);


            PedidoSelecionado?.Invoke(pedidoId);
        }

        private void dataGridViewPedidos_ColumnHeaderMouseClick(object sender, DataGridViewCellMouseEventArgs e)
        {
            string columnName = dataGridViewPedidos.Columns[e.ColumnIndex].Name;

            var pedidos = (List<PedidoFiltroDTO>)dataGridViewPedidos.DataSource;

            // Descobre o sentido da ordenação (se já está ordenando por essa coluna, inverte)
            bool ascending = dataGridViewPedidos.SortOrder != SortOrder.Ascending;

            switch (columnName)
            {
                case "ID":
                    pedidos = ascending ? pedidos.OrderBy(p => p.ID).ToList()
                                        : pedidos.OrderByDescending(p => p.ID).ToList();
                    break;

                case "Cliente":
                    pedidos = ascending ? pedidos.OrderBy(p => p.Cliente).ToList()
                                        : pedidos.OrderByDescending(p => p.Cliente).ToList();
                    break;

                case "DataPedido":
                    pedidos = ascending ? pedidos.OrderBy(p => p.DataPedido).ToList()
                                        : pedidos.OrderByDescending(p => p.DataPedido).ToList();
                    break;

                case "DataEntrega":
                    pedidos = ascending ? pedidos.OrderBy(p => p.DataEntrega).ToList()
                                        : pedidos.OrderByDescending(p => p.DataEntrega).ToList();
                    break;

                case "DataRetirada":
                    pedidos = ascending ? pedidos.OrderBy(p => p.DataRetirada).ToList()
                                        : pedidos.OrderByDescending(p => p.DataRetirada).ToList();
                    break;
            }

            // Atualiza a lista
            dataGridViewPedidos.DataSource = pedidos;

            // Define a coluna usada e mostra a setinha
            dataGridViewPedidos.Columns[e.ColumnIndex].HeaderCell.SortGlyphDirection =
                ascending ? SortOrder.Ascending : SortOrder.Descending;
        }

        private void ConfigurarColunasPrevia()
        {
            dataGridViewPre_visualizacao.AutoGenerateColumns = false;
            dataGridViewPre_visualizacao.AllowUserToAddRows = false;
            dataGridViewPre_visualizacao.AllowUserToDeleteRows = false;
            dataGridViewPre_visualizacao.ReadOnly = true;
            dataGridViewPre_visualizacao.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            dataGridViewPre_visualizacao.MultiSelect = false;
            dataGridViewPre_visualizacao.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;


            dataGridViewPre_visualizacao.Columns.Clear();

            dataGridViewPre_visualizacao.Columns.Add(new DataGridViewTextBoxColumn
            {
                Name = "Produto",
                HeaderText = "Produto",
                DataPropertyName = "Produto",
                FillWeight = 75
            });

            dataGridViewPre_visualizacao.Columns.Add(new DataGridViewTextBoxColumn
            {
                Name = "Quantidade",
                HeaderText = "Quantidade",
                DataPropertyName = "Quantidade",
                FillWeight = 25
            });
        }

        private void dataGridViewPedidos_CellClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0) return;

            var row = dataGridViewPedidos.Rows[e.RowIndex];
            if (row.Cells["ID"].Value == null)
            {
                dataGridViewPre_visualizacao.DataSource = null;
                return;
            }

            int pedidoId = Convert.ToInt32(row.Cells["ID"].Value);
            CarregarPreviaItens(pedidoId);
        }

        private void CarregarPreviaItens(int pedidoId)
        {
            var itens = _db.ProdutosPedidos
                .Include(pp => pp.Produto)
                .Where(pp => pp.PedidoId == pedidoId)
                .Select(pp => new
                {
                    Produto = (pp.Produto.Nome + " " + pp.Produto.Material + " " +
                               pp.Produto.Modelo + " " + pp.Produto.Especificacao).Trim(),
                    Quantidade = pp.Quantidade
                })
                .ToList();

            dataGridViewPre_visualizacao.DataSource = itens;
        }
    }
}
