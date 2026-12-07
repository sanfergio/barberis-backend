namespace Barbershop.Api.Models;

public class Avaliacao
{
    public int Id { get; set; }
    public int BarbeariaId { get; set; }
    public Barbearia Barbearia { get; set; } = null!;
    public int ClienteId { get; set; }
    public Cliente Cliente { get; set; } = null!;
    public int ProfissionalId { get; set; }
    public Profissional Profissional { get; set; } = null!;
    public int Nota { get; set; }
    public string Comentario { get; set; } = string.Empty;
    public DateTimeOffset CriadaEm { get; set; }
}
