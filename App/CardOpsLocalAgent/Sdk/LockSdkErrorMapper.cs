namespace CardOpsLocalAgent.Sdk;

internal static class LockSdkErrorMapper
{
    private static readonly Dictionary<int, string> Errors = new()
    {
        { 1, "Operacao concluida com sucesso." },
        { -1, "Nenhum cartao detectado no gravador." },
        { -2, "Gravador nao detectado." },
        { -3, "Cartao invalido." },
        { -4, "Tipo de cartao incorreto." },
        { -5, "Erro de leitura/escrita do cartao." },
        { -6, "Porta nao aberta ou indisponivel." },
        { -7, "Fim dos dados do cartao." },
        { -8, "Parametro invalido enviado ao SDK." },
        { -9, "Operacao invalida." },
        { -10, "Erro interno do SDK." },
        { -11, "Porta em uso por outro processo." },
        { -12, "Erro de comunicacao com o dispositivo." },
        { -20, "Erro de cliente/licenciamento." },
        { -29, "SDK nao registrado." },
        { -30, "Dados de cliente/autorizacao ausentes." },
        { -31, "Quantidade de quartos excede o limite do SDK." }
    };

    internal static string GetMessage(int code)
    {
        return Errors.TryGetValue(code, out var message)
            ? message
            : $"Erro desconhecido retornado pelo SDK: {code}.";
    }
}
