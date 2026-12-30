# EWR-GUI

Interface gráfica não oficial, para Windows (WPF, .NET 8), do [EWR (Epson Waste Reset)](https://github.com/RxNaison/Epson-Waste-Reset), de RxNaison.
Ela só executa o `ewr.exe` original e mostra o resultado: protocolo, travas, backups e conferência ficam no motor. O [README](README.md) descreve os recursos para quem usa.

## Comandos

Desenvolver no Windows, com o SDK do .NET 8 (PowerShell):

```powershell
dotnet build src
$env:EWR_ENGINE = 'C:\caminho\ewr.exe'   # sem ela, usa o ewr.exe ao lado do programa
dotnet run --project src
```

Gerar o instalador (`build\EWR-Setup.exe`), que também exige o Inno Setup:

```powershell
powershell -ExecutionPolicy Bypass -File build.ps1   # -Iscc <caminho> se o ISCC.exe não estiver no PATH
```

- `build.ps1` apaga e recria a pasta `build`.
- Não há testes automatizados. O GitHub Actions monta o instalador em cada PR para a `dev`. Avisos do compilador são erros (`TreatWarningsAsErrors`).
- No Linux dá para compilar, mas não executar: `dotnet build src -p:EnableWindowsTargeting=true`. O SDK precisa ser o da Microsoft; o pacote do Ubuntu não traz o WindowsDesktop.

## Onde fica cada coisa

| Arquivo | Papel |
| --- | --- |
| `src/Engine.cs` | Executa o `ewr.exe` com `--json` e lê as linhas `hello`, `event` e `result` |
| `src/MainWindow.xaml(.cs)` | A janela e todos os fluxos: status, reset, manutenção, backups, informações |
| `src/Eeprom.cs`, `src/EepromWindow.xaml(.cs)` | Lê as cópias da EEPROM já salvas, mostra e compara; não usa a impressora |
| `src/FatalErrors.cs`, `src/FatalWindow.xaml(.cs)` | Histórico de erros fatais: junta os códigos do `--info` aos significados dos manuais de serviço |
| `src/InfoBytes.cs` | Corrige a ordem dos bytes dos contadores e erros do `--info`, trocada no `database.json` até o EWR 1.6.2 |
| `src/Updates.cs` | Busca, confere e instala versões novas da interface e do motor |
| `src/Lang.cs` | Todos os textos, em português, inglês e espanhol |
| `src/Texts.cs` | Traduz os identificadores e códigos de erro do motor |
| `src/Theme.cs`, `src/App.xaml` | Cores dos temas claro e escuro; estilos dos controles |
| `src/Dialog.cs` | Mensagens e confirmações |
| `src/Settings.cs` | Idioma, tema e canal de atualização, em `%LOCALAPPDATA%\EWR\gui-settings.json` |
| `installer.iss` | Instalador do Inno Setup, por usuário, sem administrador |

## Regras de segurança

Um erro aqui pode danificar a impressora de alguém.

- Nunca passar `--force-yes` nem modificar o `ewr.exe`.
- Antes de zerar ou restaurar, rodar com `--dry-run` e mostrar o plano na confirmação. Só depois do sim, rodar com `--yes`.
- No reset, passar o `--model` confirmado, para que outra impressora interrompa a operação.
- Chamar `RunAsync` com `acts: true` em tudo que age na impressora: isso esconde o botão Cancelar e impede fechar a janela. Nunca matar o motor durante uma gravação.
- Sem linha `result`, o desfecho é desconhecido (`no_result`): não tratar como sucesso.
- Só a leitura de status, com a caixa marcada, pode atualizar o banco de dados, uma vez por abertura do programa. As outras chamadas levam `--no-update`.
- Registro, backups e cópias da EEPROM contêm o número de série. Não colocar no repositório, em issues nem em capturas de tela.

## Convenções

- Interface, README e commits em português; comentários do código C# e do instalador em inglês.
- Todo texto visível vai em `Lang.cs`, uma linha por chave: `chave = português | inglês | espanhol`. Os separadores são ` = ` e ` | `, com espaços, e `\n` quebra a linha. Faltar um idioma ou repetir uma chave derruba o programa ao abrir.
- No XAML, usar `{DynamicResource t.chave}`; no código, `T("chave")`. O idioma muda com o programa aberto, então o que é desenhado por código passa por `ShowView` e `SetStatus`, que sabem se redesenhar.
- Cores também por `DynamicResource`, com os nomes da paleta em `Theme.cs`, sempre nos dois temas.
- Código desconhecido vindo do motor é ignorado ou mostrado como veio, nunca motivo de falha.
- `build.ps1` tem acentos: manter o UTF-8 com BOM, que o Windows PowerShell 5.1 exige.

## Atualização com um clique

- A interface consulta `releases/latest` no GitHub, sem login, pelo número do repositório. Com o repositório privado a consulta falha em silêncio e nenhum aviso aparece.
- Canal, na aba Registro: o estável (padrão) usa `releases/latest`; o experimental lista as Releases e pega a maior versão, incluindo pré-lançamentos. Sem escolha salva, segue a versão em uso.
- Versão experimental: `1.5.0-dev.2`, que vem depois da `1.5.0-dev.1` e antes da `1.5.0`. Quem usa uma delas e escolhe o canal estável recebe a oferta de voltar para a última estável.
- O canal vale só para a interface. O motor é sempre o estável.
- O arquivo só é instalado se o SHA-256 for igual ao `digest` que o GitHub publica.
- Interface: baixa o `EWR-Setup.exe`, executa com `/atualizar=1` e fecha; o instalador espera e reabre o programa. Só funciona na cópia instalada (com `unins000.exe`).
- Motor: testa o `ewr.exe` novo em `atualizacao\`, exige a versão do contrato 1 e troca `ewr.exe` e `database.json` juntos, guardando os antigos como `*.anterior`.
- `motor.txt` registra a versão do motor, para o instalador não trocar um mais novo por um antigo.
- Nomes que precisam continuar iguais entre o C#, o instalador e as versões já instaladas: os mutexes `EWR-GUI.Running` e `EpsonWasteReset.PrinterRun`, o `AppId`, `/atualizar=1`, `motor.txt` e `EWR-Setup.exe`.

## Publicar uma versão

1. Subir `<Version>` em `src/EwrGui.csproj` (três números, como `1.4.1`). É a única fonte da versão.
2. Para trocar o motor incluído, mudar juntos `EwrVersion` e `EwrSha256` em `build.ps1` e revisar `THIRD-PARTY.md`.
3. Rodar `build.ps1` e testar o instalador por cima da versão anterior.
4. Criar a Release com a tag `v<versão>` e o arquivo `EWR-Setup.exe`, com esse nome exato. Rascunhos não chegam a ninguém, e pré-lançamentos só ao canal experimental.

Versão experimental: sai sozinha a cada mudança na `dev`, pelo `.github/workflows/experimental.yml`, sempre como pré-lançamento. O `<n>` de `-dev.<n>` é o número da execução, então renomear o arquivo reinicia a contagem. Num PR para a `dev`, ele só monta o instalador. Depois de publicar uma estável, subir `<Version>` na `dev` para a próxima, senão a publicação falha.

## Situação

- Repositório público desde dezembro de 2026. A `main` não pode ser apagada nem ter o histórico reescrito; o envio direto continua permitido.
- As mudanças entram primeiro na `dev`, por PR, e viram uma versão experimental para o Lucas testar. A `main` só recebe da `dev` o que já foi testado.
- A atualização da interface foi confirmada em uso real, da 1.4.0 para a 1.4.1.
- O instalador não tem assinatura digital, então o SmartScreen pode avisar.
