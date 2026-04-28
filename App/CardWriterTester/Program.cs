using System.Globalization;
using System.Text;

namespace CardWriterTester;

internal static class Program
{
	private static AppConfig _config = new();
	private static bool _showIntro = true;

	private static int Main(string[] args)
	{
		_config = AppConfigStore.Load();
		NormalizeConfig();

		if (TryRunCommandLine(args, out var exitCode))
		{
			return exitCode;
		}

		while (true)
		{
			TryClearConsole();
			if (_showIntro)
			{
				PrintIntroScreen();
				_showIntro = false;
			}

			PrintHeader();
			PrintCurrentConfigSummary();

			PrintMenu();
			Console.Write("Selecione uma opcao: ");

			var option = (Console.ReadLine() ?? string.Empty).Trim();
			Console.WriteLine();

			switch (option)
			{
				case "1":
					RunStart();
					break;
				case "2":
					RunTeste();
					break;
				case "3":
					RunConfig();
					break;
				case "4":
					RunCheckout();
					break;
				case "5":
					RunExtendStay();
					break;
				case "6":
					RunReadCard();
					break;
				case "7":
					RunMultipleCards();
					break;
				case "0":
					return 0;
				default:
					Console.WriteLine("Opcao invalida.");
					Pause();
					break;
			}
		}
	}

	private static bool TryRunCommandLine(string[] args, out int exitCode)
	{
		exitCode = 0;
		if (args.Length == 0)
		{
			return false;
		}

		var command = args[0].Trim().ToLowerInvariant();
		switch (command)
		{
			case "start":
					if (!TryParseIssueArguments(args, out var room, out var checkin, out var checkout, out var startWaitMs, out var startError))
				{
					WriteError(startError);
					exitCode = 1;
					return true;
				}

					if (startWaitMs > 0)
					{
						_config.WaitMs = startWaitMs;
					}

				exitCode = ExecuteIssue(room, checkin, checkout, "Cartao gravado com sucesso.", pauseAtEnd: false);
				return true;

			case "extend":
					if (!TryParseIssueArguments(args, out var extendRoom, out var extendCheckin, out var extendCheckout, out var extendWaitMs, out var extendError))
				{
					WriteError(extendError);
					exitCode = 1;
					return true;
				}

					if (extendWaitMs > 0)
					{
						_config.WaitMs = extendWaitMs;
					}

				exitCode = ExecuteIssue(extendRoom, extendCheckin, extendCheckout, "Estadia atualizada com sucesso.", pauseAtEnd: false);
				return true;

			case "read":
				exitCode = ExecuteReadCard(pauseAtEnd: false);
				return true;

			case "teste":
				exitCode = ExecuteTest(pauseAtEnd: false);
				return true;

			case "checkout":
				exitCode = ExecuteCheckout(pauseAtEnd: false);
				return true;

			default:
				WriteError($"Comando invalido: {command}");
				exitCode = 1;
				return true;
		}
	}

	private static void RunStart()
	{
		Console.WriteLine("=== START ===");

		if (!ValidateMasterConfig(out var validationError))
		{
			WriteError(validationError);
			Pause();
			return;
		}

		if (!TryGetInput(out var room, out var checkin, out var checkout, out var inputError))
		{
			WriteError($"Erro de entrada: {inputError}");
			Pause();
			return;
		}

		ExecuteIssue(room, checkin, checkout, "Cartao gravado com sucesso.", pauseAtEnd: true);
	}

	private static void RunTeste()
	{
		Console.WriteLine("=== TESTE ===");
		ExecuteTest(pauseAtEnd: true);
	}

	private static void RunCheckout()
	{
		Console.WriteLine("=== CHECKOUT ===");
		ExecuteCheckout(pauseAtEnd: true);
	}

	private static void RunExtendStay()
	{
		Console.WriteLine("=== AUMENTO DE ESTADIA ===");
		Console.WriteLine("Informe o mesmo quarto e o novo checkout para regravar o cartao.");
		RunStartWithCustomSuccessMessage("Estadia atualizada com sucesso.");
	}

	private static void RunReadCard()
	{
		Console.WriteLine("=== LER CARTAO ===");
		ExecuteReadCard(pauseAtEnd: true);
	}

	private static void RunMultipleCards()
	{
		Console.WriteLine("=== GRAVAR MULTIPLOS CARTOES ===");

		if (!ValidateMasterConfig(out var validationError))
		{
			WriteError(validationError);
			Pause();
			return;
		}

		if (!TryGetInput(out var room, out var checkin, out var checkout, out var inputError))
		{
			WriteError($"Erro de entrada: {inputError}");
			Pause();
			return;
		}

		var count = 0;
		while (true)
		{
			Console.WriteLine($"\n--- Cartao #{count + 1} ---");
			var result = ExecuteIssue(room, checkin, checkout, $"Cartao #{count + 1} gravado com sucesso.", pauseAtEnd: false);
			if (result == 0)
			{
				count++;
			}

			Console.WriteLine();
			Console.Write("Deseja gravar mais um cartao? [S/N]: ");
			var resp = (Console.ReadLine() ?? string.Empty).Trim().ToUpperInvariant();
			if (resp != "S")
			{
				break;
			}
		}

		Console.ForegroundColor = ConsoleColor.DarkCyan;
		Console.WriteLine($"\nTotal gravado: {count} cartao(oes).");
		Console.ResetColor();
		Pause();
	}

	private static void RunStartWithCustomSuccessMessage(string successMessage)
	{
		if (!ValidateMasterConfig(out var validationError))
		{
			WriteError(validationError);
			Pause();
			return;
		}

		if (!TryGetInput(out var room, out var checkin, out var checkout, out var inputError))
		{
			WriteError($"Erro de entrada: {inputError}");
			Pause();
			return;
		}

		ExecuteIssue(room, checkin, checkout, successMessage, pauseAtEnd: true);
	}

	private static void RunConfig()
	{
		while (true)
		{
			TryClearConsole();
			PrintHeader();
			Console.WriteLine("=== CONFIG ===");
			Console.WriteLine($"1. Cartao Master: {_config.MasterCardNumber}");
			Console.WriteLine($"2. Codigo Projeto: {_config.MasterProjectCode}");
			Console.WriteLine($"3. Setor Master: {_config.MasterSector}");
			Console.WriteLine($"4. LockType Preferido (0=auto,4,5): {_config.PreferredLockType}");
			Console.WriteLine($"5. IssueFlags: {_config.IssueFlags}");
			Console.WriteLine($"6. WaitMs: {_config.WaitMs}");
			Console.WriteLine("7. Salvar");
			Console.WriteLine("0. Voltar");
			Console.Write("Escolha: ");

			var option = (Console.ReadLine() ?? string.Empty).Trim();
			switch (option)
			{
				case "1":
					_config.MasterCardNumber = Ask("Informe o numero do cartao master");
					break;
				case "2":
					_config.MasterProjectCode = Ask("Informe o codigo do projeto");
					break;
				case "3":
					_config.MasterSector = AskInt("Informe o setor master", _config.MasterSector);
					break;
				case "4":
					_config.PreferredLockType = AskInt("Informe lockType (0,4,5)", _config.PreferredLockType);
					break;
				case "5":
					_config.IssueFlags = AskInt("Informe IssueFlags", _config.IssueFlags);
					break;
				case "6":
					_config.WaitMs = AskInt("Informe WaitMs", _config.WaitMs);
					break;
				case "7":
					NormalizeConfig();
					AppConfigStore.Save(_config);
					Console.WriteLine("Configuracao salva com sucesso.");
					Pause();
					break;
				case "0":
					NormalizeConfig();
					return;
				default:
					Console.WriteLine("Opcao invalida.");
					Pause();
					break;
			}
		}
	}

	private static bool TryInitializeSdk(AppConfig config, out int selectedLockType, out int initCode, out string error)
	{
		selectedLockType = 0;
		initCode = -10;
		error = string.Empty;

		try
		{
			var lockTypes = GetLockTypesToTry(config);
			initCode = TryConfigureSdk(lockTypes, out selectedLockType);
		}
		catch (DllNotFoundException)
		{
			error = "LockSDK.dll nao encontrada ou dependencias nativas ausentes na mesma pasta.";
			return false;
		}
		catch (BadImageFormatException)
		{
			error = "Incompatibilidade de arquitetura: use DLL 32 bits com exe x86.";
			return false;
		}

		if (initCode <= 0)
		{
			error = $"Falha no SDK: {LockSdkErrorMapper.GetMessage(initCode)}";
			return false;
		}

		return true;
	}

	private static bool ValidateMasterConfig(out string message)
	{
		if (string.IsNullOrWhiteSpace(_config.MasterCardNumber))
		{
			message = "Configure o Cartao Master em Config (opcao 3) antes de iniciar.";
			return false;
		}

		if (string.IsNullOrWhiteSpace(_config.MasterProjectCode))
		{
			message = "Configure o Codigo do Projeto em Config (opcao 3) antes de iniciar.";
			return false;
		}

		if (_config.MasterSector <= 0)
		{
			message = "Setor Master invalido. Configure um valor maior que 0.";
			return false;
		}

		message = string.Empty;
		return true;
	}

	private static bool TryGetInput(out string room, out DateTime checkin, out DateTime checkout, out string error)
	{
		room = Ask("Quarto (exemplo 1.1.102)");
		var checkinInput = Ask("Check-in (yyyy-MM-dd HH:mm:ss)");
		var checkoutInput = Ask("Check-out (yyyy-MM-dd HH:mm:ss)");

		if (string.IsNullOrWhiteSpace(room))
		{
			checkin = default;
			checkout = default;
			error = "quarto nao pode ser vazio.";
			return false;
		}

		if (!DateTime.TryParseExact(checkinInput, "yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture, DateTimeStyles.None, out checkin))
		{
			checkout = default;
			error = "checkin deve estar no formato yyyy-MM-dd HH:mm:ss.";
			return false;
		}

		if (!DateTime.TryParseExact(checkoutInput, "yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture, DateTimeStyles.None, out checkout))
		{
			error = "checkout deve estar no formato yyyy-MM-dd HH:mm:ss.";
			return false;
		}

		if (checkout <= checkin)
		{
			error = "checkout deve ser maior que checkin.";
			return false;
		}

		error = string.Empty;
		return true;
	}

	private static int[] GetLockTypesToTry(AppConfig config)
	{
		// Apenas lockType=5 (RF50) — lockType=4 não é utilizado nesta instalação
		if (config.PreferredLockType is 5)
		{
			return new[] { config.PreferredLockType };
		}

		return new[] { 5 };
	}

	private static int TryConfigureSdk(int[] lockTypes, out int selectedLockType)
	{
		selectedLockType = 0;
		var lastCode = -10;

		foreach (var lockType in lockTypes)
		{
			var code = LockSdkNative.TqConfig(lockType);
			if (code > 0)
			{
				selectedLockType = lockType;
				return code;
			}

			lastCode = code;
		}

		return lastCode;
	}

	private static void PrintHeader()
	{
		Console.ForegroundColor = ConsoleColor.DarkYellow;
		Console.WriteLine("+------------------------------------------------------------+");
		Console.WriteLine("|                    CARD WRITER HUB                         |");
		Console.WriteLine("+------------------------------------------------------------+");
		Console.ResetColor();
		Console.WriteLine();
	}

	private static void PrintCurrentConfigSummary()
	{
		Console.ForegroundColor = ConsoleColor.DarkCyan;
		Console.WriteLine("[CONFIGURACAO ATUAL]");
		Console.ResetColor();

		Console.WriteLine($"- MasterCard : {(string.IsNullOrWhiteSpace(_config.MasterCardNumber) ? "(nao definido)" : _config.MasterCardNumber)}");
		Console.WriteLine($"- ProjectCode: {(string.IsNullOrWhiteSpace(_config.MasterProjectCode) ? "(nao definido)" : _config.MasterProjectCode)}");
		Console.WriteLine($"- MasterSector: {_config.MasterSector}");
		Console.WriteLine($"- LockType: {_config.PreferredLockType} (0=auto)");
		Console.WriteLine();
	}

	private static void PrintMenu()
	{
		Console.ForegroundColor = ConsoleColor.DarkGreen;
		Console.WriteLine("[MENU]");
		Console.ResetColor();
		Console.WriteLine("  1. start");
		Console.WriteLine("  2. teste");
		Console.WriteLine("  3. config");
		Console.WriteLine("  4. checkout");
		Console.WriteLine("  5. aumento de estadia");
		Console.WriteLine("  6. ler cartao");
		Console.WriteLine("  7. gravar multiplos cartoes");
		Console.WriteLine("  0. sair");
		Console.WriteLine();
	}

	private static void PrintIntroScreen()
	{
		Console.ForegroundColor = ConsoleColor.DarkYellow;
		Console.WriteLine("+------------------------------------------------------------+");
		Console.WriteLine("|  Welcome to CARD WRITER HUB - Reception Test Console       |");
		Console.WriteLine("+------------------------------------------------------------+");
		Console.ResetColor();
		Console.WriteLine();

		Console.ForegroundColor = ConsoleColor.Yellow;
		Console.WriteLine("   CCCCC   AAAAA   RRRR    DDDDD");
		Console.WriteLine("   CC      AA AA   RR RR   DD  DD");
		Console.WriteLine("   CC      AAAAA   RRRR    DD  DD");
		Console.WriteLine("   CC      AA AA   RR RR   DD  DD");
		Console.WriteLine("   CCCCC   AA AA   RR  RR  DDDDD");
		Console.WriteLine();
		Console.WriteLine("   HH  HH  UU  UU  BBBB");
		Console.WriteLine("   HH  HH  UU  UU  BB BB");
		Console.WriteLine("   HHHHHH  UU  UU  BBBB");
		Console.WriteLine("   HH  HH  UU  UU  BB BB");
		Console.WriteLine("   HH  HH   UUUU   BBBB");
		Console.ResetColor();
		Console.WriteLine();

		Console.ForegroundColor = ConsoleColor.DarkGray;
		Console.WriteLine("Security notes:");
		Console.WriteLine("1) Feche o HLS antes de usar este utilitario.");
		Console.WriteLine("2) Confirme que o Cartao Master foi configurado em 3.config.");
		Console.WriteLine("3) Use somente em ambiente confiavel de recepcao.");
		Console.ResetColor();
		Console.WriteLine();

		Console.ForegroundColor = ConsoleColor.Blue;
		Console.Write("Pressione ENTER para continuar...");
		Console.ResetColor();
		Console.ReadLine();
		TryClearConsole();
	}

	private static int ExecuteIssue(string room, DateTime checkin, DateTime checkout, string successMessage, bool pauseAtEnd)
	{
		if (!ValidateMasterConfig(out var validationError))
		{
			WriteError(validationError);
			return Finish(1, pauseAtEnd);
		}

		if (!TryInitializeSdk(_config, out var selectedLockType, out var initCode, out var initError))
		{
			WriteError(initError);
			if (initCode == -2)
			{
				Console.WriteLine("Dica: feche totalmente o HLS para liberar o gravador USB.");
			}

			return Finish(1, pauseAtEnd);
		}

		var checkinStr = checkin.ToString("yyyy-MM-dd HH:mm:ss");
		var checkoutStr = checkout.ToString("yyyy-MM-dd HH:mm:ss");

		Console.WriteLine($"SDK inicializado com lockType={selectedLockType}.");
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
				_config.IssueFlags,
				_config.WaitMs);
		}
		catch (EntryPointNotFoundException)
		{
			Console.WriteLine("Funcao Ex2 nao encontrada. Usando fallback Ex.");
			issueCode = LockSdkNative.TqIssueGuestCardEx(
				cardSnr,
				room,
				checkinStr,
				checkoutStr,
				_config.IssueFlags);
		}

		if (issueCode <= 0)
		{
			WriteError($"Falha ao gravar cartao: {LockSdkErrorMapper.GetMessage(issueCode)}");
			return Finish(1, pauseAtEnd);
		}

		var snr = cardSnr.ToString().Trim();
		Console.ForegroundColor = ConsoleColor.Green;
		Console.WriteLine(successMessage);
		Console.WriteLine($"Quarto: {room}");
		Console.WriteLine($"Check-in: {checkinStr}");
		Console.WriteLine($"Check-out: {checkoutStr}");
		if (!string.IsNullOrWhiteSpace(snr))
		{
			Console.WriteLine($"CardSnr: {snr}");
		}

		Console.ResetColor();
		return Finish(0, pauseAtEnd);
	}

	private static int ExecuteReadCard(bool pauseAtEnd)
	{
		if (!TryInitializeSdk(_config, out var selectedLockType, out var initCode, out var initError))
		{
			WriteError(initError);
			if (initCode == -2)
			{
				Console.WriteLine("Dica: feche totalmente o HLS para liberar o gravador USB.");
			}

			return Finish(1, pauseAtEnd);
		}

		Console.WriteLine($"SDK inicializado com lockType={selectedLockType}.");
		Console.WriteLine("Aproxime o cartao no gravador para leitura...");

		var cardSnr = new StringBuilder(32);
		var roomNo = new StringBuilder(32);
		var checkinTime = new StringBuilder(32);
		var checkoutTime = new StringBuilder(32);
		int readCode;
		int iFlags;
		try
		{
			readCode = LockSdkNative.TqReadGuestCardEx2(cardSnr, roomNo, checkinTime, checkoutTime, out iFlags, _config.WaitMs);
		}
		catch (EntryPointNotFoundException)
		{
			WriteError("Funcao TP_ReadGuestCardEx2 nao encontrada na DLL.");
			return Finish(1, pauseAtEnd);
		}

		if (readCode <= 0)
		{
			WriteError($"Falha ao ler cartao: {LockSdkErrorMapper.GetMessage(readCode)}");
			return Finish(1, pauseAtEnd);
		}

		Console.ForegroundColor = ConsoleColor.Green;
		Console.WriteLine("Leitura realizada com sucesso.");
		Console.ResetColor();
		Console.ForegroundColor = ConsoleColor.Cyan;
		Console.WriteLine($"CardSnr   : {cardSnr.ToString().Trim()}");
		Console.WriteLine($"Quarto    : {roomNo.ToString().Trim()}");
		Console.WriteLine($"Check-in  : {checkinTime.ToString().Trim()}");
		Console.WriteLine($"Check-out : {checkoutTime.ToString().Trim()}");
		Console.WriteLine($"Flags     : {iFlags}");
		Console.ResetColor();
		return Finish(0, pauseAtEnd);
	}

	private static int ExecuteTest(bool pauseAtEnd)
	{
		if (!ValidateMasterConfig(out var validationError))
		{
			WriteError(validationError);
			return Finish(1, pauseAtEnd);
		}

		if (!TryInitializeSdk(_config, out var selectedLockType, out var initCode, out var initError))
		{
			WriteError(initError);
			Console.WriteLine($"Codigo: {initCode}");
			return Finish(1, pauseAtEnd);
		}

		Console.ForegroundColor = ConsoleColor.Green;
		Console.WriteLine($"SDK OK. lockType em uso: {selectedLockType}");
		Console.WriteLine("Ambiente pronto para gravacao.");
		Console.ResetColor();
		return Finish(0, pauseAtEnd);
	}

	private static int ExecuteCheckout(bool pauseAtEnd)
	{
		if (!ValidateMasterConfig(out var validationError))
		{
			WriteError(validationError);
			return Finish(1, pauseAtEnd);
		}

		if (!TryInitializeSdk(_config, out var selectedLockType, out var initCode, out var initError))
		{
			WriteError(initError);
			Console.WriteLine($"Codigo: {initCode}");
			return Finish(1, pauseAtEnd);
		}

		Console.WriteLine($"SDK inicializado com lockType={selectedLockType}.");
		Console.WriteLine("Aproxime o cartao para checkout...");

		var cardSnr = new StringBuilder(64);
		int cancelCode;
		try
		{
			cancelCode = LockSdkNative.TqCancelCardEx2(cardSnr, _config.WaitMs);
		}
		catch (EntryPointNotFoundException)
		{
			Console.WriteLine("Funcao TP_CancelCardEx2 nao encontrada. Usando TP_CancelCard.");
			cancelCode = LockSdkNative.TqCancelCard(cardSnr);
		}

		if (cancelCode <= 0)
		{
			WriteError($"Falha no checkout: {LockSdkErrorMapper.GetMessage(cancelCode)}");
			return Finish(1, pauseAtEnd);
		}

		Console.ForegroundColor = ConsoleColor.Green;
		Console.WriteLine("Checkout realizado com sucesso.");
		var snr = cardSnr.ToString().Trim();
		if (!string.IsNullOrWhiteSpace(snr))
		{
			Console.WriteLine($"CardSnr: {snr}");
		}

		Console.ResetColor();
		return Finish(0, pauseAtEnd);
	}

	private static int Finish(int exitCode, bool pauseAtEnd)
	{
		if (pauseAtEnd)
		{
			Pause();
		}

		return exitCode;
	}

	private static bool TryParseIssueArguments(string[] args, out string room, out DateTime checkin, out DateTime checkout, out int waitMs, out string error)
	{
		room = GetArgumentValue(args, "--room") ?? string.Empty;
		var checkinInput = GetArgumentValue(args, "--checkin") ?? string.Empty;
		var checkoutInput = GetArgumentValue(args, "--checkout") ?? string.Empty;
		var waitMsInput = GetArgumentValue(args, "--waitms") ?? string.Empty;
		waitMs = 0;

		if (string.IsNullOrWhiteSpace(room) || string.IsNullOrWhiteSpace(checkinInput) || string.IsNullOrWhiteSpace(checkoutInput))
		{
			error = "Uso: start --room <quarto> --checkin <yyyy-MM-dd HH:mm:ss> --checkout <yyyy-MM-dd HH:mm:ss> [--waitms 180000]";
			checkin = default;
			checkout = default;
			return false;
		}

		if (!DateTime.TryParseExact(checkinInput, "yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture, DateTimeStyles.None, out checkin))
		{
			error = "checkin deve estar no formato yyyy-MM-dd HH:mm:ss.";
			checkout = default;
			return false;
		}

		if (!DateTime.TryParseExact(checkoutInput, "yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture, DateTimeStyles.None, out checkout))
		{
			error = "checkout deve estar no formato yyyy-MM-dd HH:mm:ss.";
			return false;
		}

		if (checkout <= checkin)
		{
			error = "checkout deve ser maior que checkin.";
			return false;
		}

		if (!string.IsNullOrWhiteSpace(waitMsInput) && (!int.TryParse(waitMsInput, out waitMs) || waitMs <= 0))
		{
			error = "waitms deve ser um inteiro positivo em milissegundos.";
			return false;
		}

		error = string.Empty;
		return true;
	}

	private static string? GetArgumentValue(string[] args, string key)
	{
		for (var i = 1; i < args.Length - 1; i++)
		{
			if (string.Equals(args[i], key, StringComparison.OrdinalIgnoreCase))
			{
				return args[i + 1];
			}
		}

		return null;
	}

	private static void TryClearConsole()
	{
		if (Console.IsOutputRedirected)
		{
			return;
		}

		try
		{
			Console.Clear();
		}
		catch (IOException)
		{
		}
	}

	private static string Ask(string label)
	{
		Console.Write($"{label}: ");
		return (Console.ReadLine() ?? string.Empty).Trim();
	}

	private static int AskInt(string label, int current)
	{
		Console.Write($"{label} [{current}]: ");
		var value = (Console.ReadLine() ?? string.Empty).Trim();
		if (string.IsNullOrWhiteSpace(value))
		{
			return current;
		}

		return int.TryParse(value, out var parsed) ? parsed : current;
	}

	private static void NormalizeConfig()
	{
		if (_config.PreferredLockType != 0 && _config.PreferredLockType != 4 && _config.PreferredLockType != 5)
		{
			_config.PreferredLockType = 0;
		}

		if (_config.MasterSector <= 0)
		{
			_config.MasterSector = 1;
		}

		if (_config.WaitMs <= 0)
		{
			_config.WaitMs = 5000;
		}
	}

	private static void WriteError(string message)
	{
		Console.ForegroundColor = ConsoleColor.Red;
		Console.WriteLine(message);
		Console.ResetColor();
	}

	private static void Pause()
	{
		Console.WriteLine();
		Console.Write("Pressione ENTER para continuar...");
		Console.ReadLine();
	}
}
