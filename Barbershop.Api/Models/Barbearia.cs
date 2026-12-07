namespace Barbershop.Api.Models;

public class Barbearia
{
    public int Id { get; set; }
    public string Nome { get; set; } = string.Empty;
    public string Nickname { get; set; } = string.Empty;
    public string Descricao { get; set; } = string.Empty;
    public string Endereco { get; set; } = string.Empty;
    public bool EnderecoValidado { get; set; }
    public bool AdsStatus { get; set; }
    public double Latitude { get; set; }
    public double Longitude { get; set; }
    public TimeOnly HoraAbertura { get; set; } = new(9, 0);
    public TimeOnly HoraFechamento { get; set; } = new(19, 0);
    public int BarbeiroId { get; set; }
    public List<ImagemBarbearia> Imagens { get; set; } = [];
}

public class Profissional
{
    public int Id { get; set; }
    public int BarbeariaId { get; set; }
    public Barbearia Barbearia { get; set; } = null!;
    public string Nome { get; set; } = string.Empty;
    public bool Ativo { get; set; } = true;
}
