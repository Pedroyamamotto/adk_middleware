using System.Globalization;
using System.Text;

namespace CardWriterTester;

internal static class Program
{
	private static int Main(string[] args)
	{
		const int issueFlags = 0;
		const int waitMs = 5000;

		Console.WriteLine("=== CardWriterTester ===");
		Console.WriteLine("Teste de gravacao de cartao RFID para fechadura hoteleira");
		Console.WriteLine();

		if (!TryGetInput(args, out var room, out var checkin, out var checkout, out var inputError))
		{
			Console.ForegroundColor = ConsoleColor.Red;
			Console.WriteLine($"Erro de entrada: {inputError}");
			Console.ResetColor();
			PrintUsage();
			return 2;
		}

		Console.WriteLine("Inicializando SDK...");

		var lockTypes = GetLockTypesToTry(args);
		var selectedLockType = 0;
		int configCode;
		try
		{
			configCode = TryConfigureSdk(lockTypes, out selectedLockType);
		}
		catch (DllNotFoundException)
		{
			Console.ForegroundColor = ConsoleColor.Red;
			Console.WriteLine("LockSDK.dll nao encontrada. Coloque a DLL na mesma pasta do exe.");
			Console.ResetColor();
			return 3;
		}
		catch (BadImageFormatException)
		{
			Console.ForegroundColor = ConsoleColor.Red;
			Console.WriteLine("Incompatibilidade de arquitetura: use DLL 32 bits com exe x86.");
			Console.ResetColor();
			return 4;
		}

		if (configCode <= 0)
		{
			Console.ForegroundColor = ConsoleColor.Red;
			Console.WriteLine($"Falha no SDK: {LockSdkErrorMapper.GetMessage(configCode)}");
			Console.WriteLine("Dica: feche completamente o HLS antes de testar aqui (porta USB pode ficar ocupada).\n");
			Console.ResetColor();
			return 5;
		}

		Console.WriteLine($"SDK inicializado com lockType={selectedLockType}.");

		var checkinStr = checkin.ToString("yyyy-MM-dd HH:mm:ss");
		var checkoutStr = checkout.ToString("yyyy-MM-dd HH:mm:ss");

		Console.WriteLine("Aproxime o cartao no gravador...");
		var cardSnr = new StringBuilder(64);

		int issueCode;
		try
		{
			issueCode = LockSdkNative.TqIssueGuestCardEx2(
				cardSnr,
				room,
				checkinStr,
				checkoutStr,
				issueFlags,
				waitMs);
		}
		catch (EntryPointNotFoundException)
		{
			Console.WriteLine("Funcao Ex2 nao encontrada. Usando fallback Ex.");
			issueCode = LockSdkNative.TqIssueGuestCardEx(
				cardSnr,
				room,
				checkinStr,
				checkoutStr,
				issueFlags);
		}

		if (issueCode <= 0)
		{
			Console.ForegroundColor = ConsoleColor.Red;
			Console.WriteLine($"Falha ao gravar cartao: {LockSdkErrorMapper.GetMessage(issueCode)}");
			if (issueCode == -2)
			{
				Console.WriteLine("Dica: confirme se o software HLS foi fechado e aguarde 3-5 segundos antes de tentar novamente.");
				Console.WriteLine("Dica: teste novamente informando lock type manual: CardWriterTester.exe --lockType=4 ... ou --lockType=5 ...");
			}
			Console.ResetColor();
			return 6;
		}

		var snr = cardSnr.ToString().Trim();
		Console.ForegroundColor = ConsoleColor.Green;
		Console.WriteLine("Cartao gravado com sucesso.");
		Console.WriteLine($"Quarto: {room}");
		Console.WriteLine($"Check-in: {checkinStr}");
		Console.WriteLine($"Check-out: {checkoutStr}");
		if (!string.IsNullOrWhiteSpace(snr))
		{
			Console.WriteLine($"CardSnr: {snr}");
		}

		Console.ResetColor();
		return 0;
	}

	private static bool TryGetInput(string[] args, out string room, out DateTime checkin, out DateTime checkout, out string error)
	{
		room = string.Empty;
		checkin = default;
		checkout = default;
		error = string.Empty;

		var positionalArgs = args
			.Where(a => !a.StartsWith("--lockType=", StringComparison.OrdinalIgnoreCase))
			.ToArray();

		if (positionalArgs.Length >= 3)
		{
			room = positionalArgs[0].Trim();
			if (!DateTime.TryParse(positionalArgs[1], CultureInfo.InvariantCulture, DateTimeStyles.AssumeLocal, out checkin))
			{
				error = "checkin invalido.";
				return false;
			}

			if (!DateTime.TryParse(positionalArgs[2], CultureInfo.InvariantCulture, DateTimeStyles.AssumeLocal, out checkout))
			{
				error = "checkout invalido.";
				return false;
			}
		}
		else
		{
			Console.Write("Quarto: ");
			room = (Console.ReadLine() ?? string.Empty).Trim();

			Console.Write("Check-in (yyyy-MM-dd HH:mm:ss): ");
			var checkinInput = (Console.ReadLine() ?? string.Empty).Trim();

			Console.Write("Check-out (yyyy-MM-dd HH:mm:ss): ");
			var checkoutInput = (Console.ReadLine() ?? string.Empty).Trim();

			if (!DateTime.TryParseExact(checkinInput, "yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture, DateTimeStyles.None, out checkin))
			{
				error = "checkin deve estar no formato yyyy-MM-dd HH:mm:ss.";
				return false;
			}

			if (!DateTime.TryParseExact(checkoutInput, "yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture, DateTimeStyles.None, out checkout))
			{
				error = "checkout deve estar no formato yyyy-MM-dd HH:mm:ss.";
				return false;
			}
		}

		if (string.IsNullOrWhiteSpace(room))
		{
			error = "quarto nao pode ser vazio.";
			return false;
		}

		if (checkout <= checkin)
		{
			error = "checkout deve ser maior que checkin.";
			return false;
		}

		return true;
	}

	private static void PrintUsage()
	{
		Console.WriteLine();
		Console.WriteLine("Uso por argumentos:");
		Console.WriteLine("  CardWriterTester.exe [--lockType=4|5] <room> <checkin> <checkout>");
		Console.WriteLine("Exemplo:");
		Console.WriteLine("  CardWriterTester.exe --lockType=4 305 \"2026-04-22 14:00:00\" \"2026-04-25 12:00:00\"");
	}

	private static int[] GetLockTypesToTry(string[] args)
	{
		const string prefix = "--lockType=";
		foreach (var arg in args)
		{
			if (!arg.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
			{
				continue;
			}

			var value = arg[prefix.Length..];
			if (int.TryParse(value, out var lockType) && (lockType == 4 || lockType == 5))
			{
				return new[] { lockType };
			}
		}

		return new[] { 4, 5 };
	}

	private static int TryConfigureSdk(int[] lockTypes, out int selectedLockType)
	{
		selectedLockType = 0;
		var lastCode = -10;

		foreach (var lockType in lockTypes)
		{
			Console.WriteLine($"Tentando inicializar lockType={lockType}...");
			var code = LockSdkNative.TqConfig(lockType);
			if (code > 0)
			{
				selectedLockType = lockType;
				return code;
			}

			lastCode = code;
			Console.WriteLine($"lockType={lockType} falhou: {LockSdkErrorMapper.GetMessage(code)}");
		}

		return lastCode;
	}
}
