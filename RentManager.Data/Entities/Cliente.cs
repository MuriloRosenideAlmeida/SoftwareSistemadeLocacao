namespace RentManager.Data.Entities;

public abstract class Cliente
{
    public int ID { get; set; }
    public string Nome { get; set; }
    public ICollection<Contato> Contatos { get; set; } = new List<Contato>();
    public string? Rua { get; set; }
    public string? Bairro { get; set; }
    public string? Numero { get; set; }
    public string? CEP { get; set; }
    public string? Cidade { get; set; }
    public string? Estado { get; set; }
    public string? Complemento { get; set; }
    public DateTime DataCadastro { get; set; } = DateTime.Today;
<<<<<<< HEAD

=======
>>>>>>> 2a222e3 (Correção dos bugs de data de cadastro de clientes)
    public abstract string ObterDocumento();




}
