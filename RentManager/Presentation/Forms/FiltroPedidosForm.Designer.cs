namespace RentManager
{
    partial class FiltroPedidosForm
    {
        /// <summary>
        /// Required designer variable.
        /// </summary>
        private System.ComponentModel.IContainer components = null;

        /// <summary>
        /// Clean up any resources being used.
        /// </summary>
        /// <param name="disposing">true if managed resources should be disposed; otherwise, false.</param>
        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        #region Windows Form Designer generated code

        /// <summary>
        /// Required method for Designer support - do not modify
        /// the contents of this method with the code editor.
        /// </summary>
        private void InitializeComponent()
        {
            label1 = new Label();
            label2 = new Label();
            dateTimePickerInicial = new DateTimePicker();
            dateTimePickerFinal = new DateTimePicker();
            dataGridViewPedidos = new DataGridView();
            ID = new DataGridViewTextBoxColumn();
            Cliente = new DataGridViewTextBoxColumn();
            DataPedido = new DataGridViewTextBoxColumn();
            DataEntrega = new DataGridViewTextBoxColumn();
            DataRetirada = new DataGridViewTextBoxColumn();
            labelID = new Label();
            designTextBoxID = new RentManager.Design.DesignTextBox();
            designButtonBuscar = new RentManager.Design.DesignButton();
            designTextBoxNomeCliente = new RentManager.Design.DesignTextBox();
            dataGridViewPre_visualizacao = new DataGridView();
            labelPre_visualizacao = new Label();
            ((System.ComponentModel.ISupportInitialize)dataGridViewPedidos).BeginInit();
            ((System.ComponentModel.ISupportInitialize)dataGridViewPre_visualizacao).BeginInit();
            SuspendLayout();
            // 
            // label1
            // 
            label1.AutoSize = true;
            label1.Location = new Point(238, 73);
            label1.Name = "label1";
            label1.Size = new Size(65, 15);
            label1.TabIndex = 0;
            label1.Text = "Data Inicial";
            // 
            // label2
            // 
            label2.AutoSize = true;
            label2.Location = new Point(450, 73);
            label2.Name = "label2";
            label2.Size = new Size(59, 15);
            label2.TabIndex = 1;
            label2.Text = "Data Final";
            // 
            // dateTimePickerInicial
            // 
            dateTimePickerInicial.Format = DateTimePickerFormat.Short;
            dateTimePickerInicial.Location = new Point(229, 91);
            dateTimePickerInicial.Name = "dateTimePickerInicial";
            dateTimePickerInicial.Size = new Size(96, 23);
            dateTimePickerInicial.TabIndex = 2;
            dateTimePickerInicial.Value = new DateTime(2025, 8, 26, 0, 0, 0, 0);
            // 
            // dateTimePickerFinal
            // 
            dateTimePickerFinal.Format = DateTimePickerFormat.Short;
            dateTimePickerFinal.Location = new Point(438, 91);
            dateTimePickerFinal.Name = "dateTimePickerFinal";
            dateTimePickerFinal.Size = new Size(97, 23);
            dateTimePickerFinal.TabIndex = 3;
            // 
            // dataGridViewPedidos
            // 
            dataGridViewPedidos.BackgroundColor = SystemColors.Control;
            dataGridViewPedidos.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.AutoSize;
            dataGridViewPedidos.Columns.AddRange(new DataGridViewColumn[] { ID, Cliente, DataPedido, DataEntrega, DataRetirada });
            dataGridViewPedidos.Location = new Point(34, 196);
            dataGridViewPedidos.Name = "dataGridViewPedidos";
            dataGridViewPedidos.Size = new Size(709, 332);
            dataGridViewPedidos.TabIndex = 5;
            dataGridViewPedidos.CellClick += dataGridViewPedidos_CellClick;
            dataGridViewPedidos.CellDoubleClick += dataGridViewPedidos_CellDoubleClick;
            dataGridViewPedidos.ColumnHeaderMouseClick += dataGridViewPedidos_ColumnHeaderMouseClick;
            // 
            // ID
            // 
            ID.DataPropertyName = "ID";
            ID.FillWeight = 10F;
            ID.HeaderText = "Codigo";
            ID.Name = "ID";
            // 
            // Cliente
            // 
            Cliente.DataPropertyName = "Cliente";
            Cliente.FillWeight = 40F;
            Cliente.HeaderText = "Cliente";
            Cliente.Name = "Cliente";
            // 
            // DataPedido
            // 
            DataPedido.DataPropertyName = "DataPedido";
            DataPedido.FillWeight = 17F;
            DataPedido.HeaderText = "Data Pedido";
            DataPedido.Name = "DataPedido";
            // 
            // DataEntrega
            // 
            DataEntrega.DataPropertyName = "DataEntrega";
            DataEntrega.FillWeight = 17F;
            DataEntrega.HeaderText = "Data Entrega";
            DataEntrega.Name = "DataEntrega";
            // 
            // DataRetirada
            // 
            DataRetirada.DataPropertyName = "DataRetirada";
            DataRetirada.FillWeight = 16F;
            DataRetirada.HeaderText = "Data Retirada";
            DataRetirada.Name = "DataRetirada";
            // 
            // labelID
            // 
            labelID.AutoSize = true;
            labelID.Location = new Point(58, 70);
            labelID.Name = "labelID";
            labelID.Size = new Size(46, 15);
            labelID.TabIndex = 7;
            labelID.Text = "Codigo";
            // 
            // designTextBoxID
            // 
            designTextBoxID.BackColor = SystemColors.Window;
            designTextBoxID.BorderColor = Color.MediumSlateBlue;
            designTextBoxID.BorderFocusColor = Color.HotPink;
            designTextBoxID.BorderRadius = 15;
            designTextBoxID.BorderSize = 1;
            designTextBoxID.CharacterCasing = CharacterCasing.Normal;
            designTextBoxID.Font = new Font("Segoe UI", 9.5F);
            designTextBoxID.ForceUpperCase = false;
            designTextBoxID.ForeColor = SystemColors.WindowText;
            designTextBoxID.Location = new Point(38, 86);
            designTextBoxID.Multiline = false;
            designTextBoxID.Name = "designTextBoxID";
            designTextBoxID.Padding = new Padding(10, 7, 10, 7);
            designTextBoxID.PasswordChar = false;
            designTextBoxID.PlaceholderColor = Color.DarkGray;
            designTextBoxID.PlaceholderText = "Codigo";
            designTextBoxID.ReadOnly = false;
            designTextBoxID.SelectionLength = 0;
            designTextBoxID.SelectionStart = 0;
            designTextBoxID.Size = new Size(100, 32);
            designTextBoxID.TabIndex = 8;
            designTextBoxID.UnderlinedStyle = false;
            // 
            // designButtonBuscar
            // 
            designButtonBuscar.BackColor = Color.MediumSlateBlue;
            designButtonBuscar.BackgroundColor = Color.MediumSlateBlue;
            designButtonBuscar.BorderColor = Color.PaleVioletRed;
            designButtonBuscar.BorderRadius = 20;
            designButtonBuscar.BorderSize = 0;
            designButtonBuscar.FlatAppearance.BorderSize = 0;
            designButtonBuscar.FlatStyle = FlatStyle.Flat;
            designButtonBuscar.ForeColor = Color.White;
            designButtonBuscar.Location = new Point(626, 87);
            designButtonBuscar.Name = "designButtonBuscar";
            designButtonBuscar.Size = new Size(118, 38);
            designButtonBuscar.TabIndex = 9;
            designButtonBuscar.Text = "Buscar";
            designButtonBuscar.TextColor = Color.White;
            designButtonBuscar.UseVisualStyleBackColor = false;
            designButtonBuscar.Click += designButtonBuscar_Click;
            // 
            // designTextBoxNomeCliente
            // 
            designTextBoxNomeCliente.BackColor = SystemColors.Window;
            designTextBoxNomeCliente.BorderColor = Color.MediumSlateBlue;
            designTextBoxNomeCliente.BorderFocusColor = Color.HotPink;
            designTextBoxNomeCliente.BorderRadius = 15;
            designTextBoxNomeCliente.BorderSize = 1;
            designTextBoxNomeCliente.CharacterCasing = CharacterCasing.Normal;
            designTextBoxNomeCliente.Font = new Font("Segoe UI", 9.5F);
            designTextBoxNomeCliente.ForceUpperCase = false;
            designTextBoxNomeCliente.ForeColor = SystemColors.WindowText;
            designTextBoxNomeCliente.Location = new Point(38, 135);
            designTextBoxNomeCliente.Multiline = false;
            designTextBoxNomeCliente.Name = "designTextBoxNomeCliente";
            designTextBoxNomeCliente.Padding = new Padding(10, 7, 10, 7);
            designTextBoxNomeCliente.PasswordChar = false;
            designTextBoxNomeCliente.PlaceholderColor = Color.DarkGray;
            designTextBoxNomeCliente.PlaceholderText = "Nome do Cliente";
            designTextBoxNomeCliente.ReadOnly = false;
            designTextBoxNomeCliente.SelectionLength = 0;
            designTextBoxNomeCliente.SelectionStart = 0;
            designTextBoxNomeCliente.Size = new Size(497, 32);
            designTextBoxNomeCliente.TabIndex = 10;
            designTextBoxNomeCliente.UnderlinedStyle = false;
            // 
            // dataGridViewPre_visualizacao
            // 
            dataGridViewPre_visualizacao.BackgroundColor = SystemColors.Control;
            dataGridViewPre_visualizacao.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.AutoSize;
            dataGridViewPre_visualizacao.Location = new Point(776, 91);
            dataGridViewPre_visualizacao.Name = "dataGridViewPre_visualizacao";
            dataGridViewPre_visualizacao.RowHeadersVisible = false;
            dataGridViewPre_visualizacao.Size = new Size(348, 437);
            dataGridViewPre_visualizacao.TabIndex = 11;
            // 
            // labelPre_visualizacao
            // 
            labelPre_visualizacao.AutoSize = true;
            labelPre_visualizacao.Location = new Point(776, 70);
            labelPre_visualizacao.Name = "labelPre_visualizacao";
            labelPre_visualizacao.Size = new Size(91, 15);
            labelPre_visualizacao.TabIndex = 12;
            labelPre_visualizacao.Text = "Pré Visualização";
            // 
            // FiltroPedidosForm
            // 
            AutoScaleDimensions = new SizeF(7F, 15F);
            AutoScaleMode = AutoScaleMode.Font;
            ClientSize = new Size(1154, 550);
            Controls.Add(labelPre_visualizacao);
            Controls.Add(dataGridViewPre_visualizacao);
            Controls.Add(designTextBoxNomeCliente);
            Controls.Add(designButtonBuscar);
            Controls.Add(designTextBoxID);
            Controls.Add(labelID);
            Controls.Add(dataGridViewPedidos);
            Controls.Add(dateTimePickerFinal);
            Controls.Add(dateTimePickerInicial);
            Controls.Add(label2);
            Controls.Add(label1);
            Name = "FiltroPedidosForm";
            Text = "Filtro de Pedidos";
            Load += FiltroPedidos_Load;
            ((System.ComponentModel.ISupportInitialize)dataGridViewPedidos).EndInit();
            ((System.ComponentModel.ISupportInitialize)dataGridViewPre_visualizacao).EndInit();
            ResumeLayout(false);
            PerformLayout();
        }

        #endregion

        private Label label1;
        private Label label2;
        private DateTimePicker dateTimePickerInicial;
        private DateTimePicker dateTimePickerFinal;
        private DataGridView dataGridViewPedidos;
        private DataGridViewTextBoxColumn ID;
        private DataGridViewTextBoxColumn Cliente;
        private DataGridViewTextBoxColumn DataPedido;
        private DataGridViewTextBoxColumn DataEntrega;
        private DataGridViewTextBoxColumn DataRetirada;
        private Label labelID;
        private Design.DesignTextBox designTextBoxID;
        private Design.DesignButton designButtonBuscar;
        private Design.DesignTextBox designTextBoxNomeCliente;
        private DataGridView dataGridViewPre_visualizacao;
        private Label labelPre_visualizacao;
    }
}