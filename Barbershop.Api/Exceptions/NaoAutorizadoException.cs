namespace Barbershop.Api.Exceptions;

public class NaoAutorizadoException(string mensagem) : Exception(mensagem);
