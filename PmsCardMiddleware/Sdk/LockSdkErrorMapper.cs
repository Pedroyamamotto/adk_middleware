namespace PmsCardMiddleware.Sdk;

internal static class LockSdkErrorMapper
{
    private static readonly Dictionary<int, string> Errors = new()
    {
        { 1, "Operação concluída com sucesso." },
        { -1, "Nenhum cartão detectado no gravador." },
        { -2, "Gravador não detectado." },
        { -3, "Cartão inválido." },
        { -4, "Tipo de cartão incorreto." },
        { -5, "Erro de leitura/escrita do cartão." },
        { -6, "Porta não aberta ou indisponível." },
        { -7, "Fim dos dados do cartão." },
        { -8, "Parâmetro inválido enviado ao SDK." },
        { -9, "Operação inválida." },
        { -10, "Erro interno do SDK." },
        { -11, "Porta em uso por outro processo." },
        { -12, "Erro de comunicação com o dispositivo." },
        { -20, "Erro de cliente/licenciamento." },
        { -29, "SDK não registrado." },
        { -30, "Dados de cliente/autorização ausentes." },
        { -31, "Quantidade de quartos excede o limite do SDK." }
    };

    internal static string GetMessage(int code)
    {
        return Errors.TryGetValue(code, out var message)
            ? message
            : $"Erro desconhecido retornado pelo SDK: {code}.";
    }
}
