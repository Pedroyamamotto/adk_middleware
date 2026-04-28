# CardWriterTester (cliente)

Executavel de teste para gravar cartao RFID no gravador USB.

## O que testar

- Escrita de cartao para abertura da fechadura
- Validade de acesso por check-in/check-out

## Passo a passo

1. Copie `CardWriterTester.exe` para uma pasta no PC de teste.
2. Copie `LockSDK.dll` (fornecida pelo fabricante) para a mesma pasta do exe.
3. Conecte o gravador USB.
4. Execute `CardWriterTester.exe`.
5. Informe:
   - quarto
   - check-in (yyyy-MM-dd HH:mm:ss)
   - check-out (yyyy-MM-dd HH:mm:ss)
6. Aproxime o cartao quando solicitado.

## Resultado esperado

- Mensagem `Cartao gravado com sucesso`.
- Cartao deve abrir a fechadura do quarto informado dentro do periodo configurado.

## Erros comuns

- `LockSDK.dll nao encontrada`: DLL nao esta na mesma pasta do exe.
- `Incompatibilidade de arquitetura`: DLL 32 bits com exe nao-x86 (use build x86).
- `Gravador nao detectado`: verificar cabo USB, driver e alimentacao.
