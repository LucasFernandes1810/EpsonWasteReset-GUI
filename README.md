# EWR-GUI

Interface gráfica **não oficial**, para Windows, do [EWR (Epson Waste Reset)](https://github.com/RxNaison/Epson-Waste-Reset),
o programa gratuito de RxNaison que zera o contador das almofadas de tinta de impressoras Epson.

![Tela principal](docs/tela.png)

Todo o trabalho com a impressora é feito pelo `ewr.exe` original, sem modificações. Esta interface apenas o executa e mostra o resultado.
Este projeto não tem ligação com o autor do EWR nem com a Seiko Epson. Epson é marca de seu respectivo dono.

## O que faz

- Mostra o nível das almofadas e da tinta, e zera os contadores, com confirmação antes e conferência depois.
- Guarda um backup antes de cada gravação e permite restaurá-lo.
- Teste de bicos (padrão comum ou alternativo), limpeza da cabeça e carga de tinta (Ink Charge).
- Número de série, firmware e páginas impressas.
- Histórico dos últimos erros fatais guardados pela impressora, com o significado dos códigos conhecidos.
- Cópia da EEPROM, com uma tela para ver os valores e comparar duas cópias.
- Conexão por USB ou pela rede, com atalho para a página de configuração da impressora na rede.
- Português, inglês e espanhol; tema claro e escuro.
- Avisa quando sai uma versão nova da interface ou do EWR e a instala com um clique.
- Na aba **Registro**, permite escolher entre atualizações estáveis (o padrão) e experimentais, que chegam antes mas ainda estão em teste.

## Instalar

Baixe o `EWR-Setup.exe` na página de [Releases](https://github.com/LucasFernandes1810/EpsonWasteReset-GUI/releases/latest). Funciona no Windows 10 e 11 de 64 bits e não precisa de administrador.
Como o instalador não tem assinatura digital, o Windows pode mostrar um aviso.

## Antes de usar

- O reset zera **só o contador**. A tinta continua nas almofadas: limpe-as ou troque-as para evitar vazamento.
- Leia o status e confira o modelo e o número de série antes de zerar.
- Não desligue a impressora nem tire o cabo durante uma gravação.
- Use por sua conta e risco. O programa é fornecido sem garantia.

Ao pedir ajuda, lembre que o registro, os backups e as cópias da EEPROM contêm o **número de série** da impressora.

## Compilar

Com o SDK do .NET 8 e o [Inno Setup](https://jrsoftware.org/isinfo.php) instalados:

```powershell
powershell -ExecutionPolicy Bypass -File build.ps1
```

O script baixa o EWR oficial, confere o SHA-256 e gera `build\EWR-Setup.exe`. Se o `ISCC.exe` não estiver no PATH, use `-Iscc` com o caminho dele.

A interface usa o contrato [`--json`](https://github.com/RxNaison/Epson-Waste-Reset/blob/main/docs/json-output.md) do EWR e nunca passa `--force-yes`.
Em desenvolvimento, a variável `EWR_ENGINE` aponta para um `ewr.exe` em outra pasta. Os textos dos três idiomas ficam em `src/Lang.cs`.

## Licença

[Apache 2.0](LICENSE). Os componentes incluídos estão em [THIRD-PARTY.md](THIRD-PARTY.md).
