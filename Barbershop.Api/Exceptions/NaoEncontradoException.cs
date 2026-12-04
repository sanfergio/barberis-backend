namespace Barbershop.Api.Exceptions;

public class NaoEncontradoException(string mensagem) : Exception(mensagem);
