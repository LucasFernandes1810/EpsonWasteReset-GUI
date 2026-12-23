# Componentes de terceiros

O instalador do EWR-GUI inclui:

| Componente | Autor | Licença |
| --- | --- | --- |
| [EWR (Epson Waste Reset)](https://github.com/RxNaison/Epson-Waste-Reset): `ewr.exe` e `database.json`, sem modificações | RxNaison | [Apache 2.0](licenses/EWR-LICENSE.txt) |
| [libusb](https://github.com/libusb/libusb) 1.0.29, dentro do `ewr.exe` | Autores do libusb | [LGPL 2.1](licenses/libusb-LGPL-2.1.txt) |
| [JSON for Modern C++](https://github.com/nlohmann/json), dentro do `ewr.exe` | Niels Lohmann | [MIT](licenses/nlohmann-json-MIT.txt) |
| [.NET 8](https://github.com/dotnet/runtime) e [WPF](https://github.com/dotnet/wpf) | .NET Foundation e colaboradores | [Licença](licenses/dotnet-LICENSE.txt), [avisos](licenses/dotnet-THIRD-PARTY-NOTICES.txt) |

O código-fonte do `ewr.exe`, com as instruções para compilá-lo com outra versão do libusb, está no repositório do EWR.
