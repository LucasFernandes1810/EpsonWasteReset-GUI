using System.Globalization;
using System.Windows;

namespace EwrGui;

/// <summary>Interface languages. XAML reads the texts as dynamic resources, code through <see cref="T"/>.</summary>
public static class Lang
{
    public static readonly string[] Codes = ["pt", "en", "es"];
    static readonly Dictionary<string, string[]> Table = Parse();
    static int _index;

    public static string Code => Codes[_index];
    public static CultureInfo Culture => CultureInfo.GetCultureInfo(Code switch { "pt" => "pt-BR", "es" => "es-ES", _ => "en-US" });

    public static string SystemDefault()
    {
        var system = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName;
        return Codes.Contains(system) ? system : "en";
    }

    public static void Use(string code)
    {
        _index = Math.Max(0, Array.IndexOf(Codes, code));
        foreach (var (key, texts) in Table) Application.Current.Resources["t." + key] = texts[_index];
    }

    public static bool Has(string key) => Table.ContainsKey(key);
    public static string T(string key) => Table.TryGetValue(key, out var texts) ? texts[_index] : key;
    public static string T(string key, params object?[] args) => string.Format(Culture, T(key), args);

    // key = Portuguese | English | Spanish; "\n" is a line break.
    static Dictionary<string, string[]> Parse()
    {
        var table = new Dictionary<string, string[]>();
        foreach (var line in Source.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            var cut = line.IndexOf(" = ", StringComparison.Ordinal);
            var texts = line[(cut + 3)..].Split(" | ").Select(t => t.Replace("\\n", "\n")).ToArray();
            if (texts.Length != Codes.Length) throw new FormatException(line);
            table.Add(line[..cut], texts);
        }
        return table;
    }

    const string Source = """
        app = Reset de Almofadas Epson | Epson Waste Ink Reset | Reset de Almohadillas Epson
        language = Idioma | Language | Idioma
        theme = Tema | Theme | Tema
        theme.system = Tema do Windows | Windows theme | Tema de Windows
        theme.light = Claro | Light | Claro
        theme.dark = Escuro | Dark | Oscuro
        printer = Impressora | Printer | Impresora
        model = Modelo | Model | Modelo
        search = Procurar | Search | Buscar
        ip = Endereço IP | IP address | Dirección IP
        ip.tip = Endereço IP da impressora, por exemplo 192.168.1.100 | The printer's IP address, for example 192.168.1.100 | Dirección IP de la impresora, por ejemplo 192.168.1.100
        ip.use = Usar este IP | Use this IP | Usar esta IP
        ip.bad = Digite um endereço IP válido, por exemplo 192.168.1.100. | Enter a valid IP address, for example 192.168.1.100. | Escriba una dirección IP válida, por ejemplo 192.168.1.100.
        updatedb = Atualizar banco de dados na primeira leitura | Update the database on the first reading | Actualizar la base de datos en la primera lectura
        cancel = Cancelar | Cancel | Cancelar
        ok = OK | OK | Aceptar
        yes = Sim | Yes | Sí
        no = Não | No | No
        tab.reset = Reset | Reset | Reset
        tab.maintenance = Manutenção | Maintenance | Mantenimiento
        tab.backups = Backups | Backups | Copias de seguridad
        tab.info = Informações | Information | Información
        tab.log = Registro | Log | Registro
        status.read = Ler status | Read status | Leer estado
        reset.waste = Zerar almofadas de tinta… | Reset waste ink pads… | Reiniciar almohadillas…
        reset.ink = Zerar nível dos cartuchos… | Reset cartridge levels… | Reiniciar nivel de cartuchos…
        reset.ink.tip = Só para modelos que guardam o nível de tinta na própria impressora | Only for models that keep ink levels in the printer itself | Solo para modelos que guardan el nivel de tinta en la impresora
        first = Conecte a impressora pelo cabo USB, ligue-a e clique em “Ler status”. A leitura não altera nada na impressora. | Connect the printer with a USB cable, turn it on and click “Read status”. Reading changes nothing on the printer. | Conecte la impresora por USB, enciéndala y haga clic en “Leer estado”. La lectura no cambia nada en la impresora.
        stale.target = Clique em “Ler status” para ler esta impressora. | Click “Read status” to read this printer. | Haga clic en “Leer estado” para leer esta impresora.
        stale.failed = A última leitura não foi concluída. | The last reading did not complete. | La última lectura no se completó.
        stale.changed = Os valores podem ter mudado. Clique em “Ler status” para ler de novo. | The values may have changed. Click “Read status” to read them again. | Los valores pueden haber cambiado. Haga clic en “Leer estado” para leerlos de nuevo.
        nozzle.h = Verificação dos bicos | Nozzle check | Prueba de inyectores
        nozzle.p = Imprime o padrão de teste. Coloque papel comum na bandeja. | Prints the test pattern. Load plain paper. | Imprime el patrón de prueba. Cargue papel normal.
        nozzle.alt = Imprime o padrão alternativo, que só alguns modelos têm. Coloque papel comum na bandeja. | Prints the alternate pattern, which only some models have. Load plain paper. | Imprime el patrón alternativo, que solo tienen algunos modelos. Cargue papel normal.
        nozzle.body = Padrão: {0}.\n{1} | Pattern: {0}.\n{1} | Patrón: {0}.\n{1}
        nozzle.b = Imprimir teste de bicos… | Print nozzle check… | Imprimir prueba…
        nozzle.q = Imprimir o teste de bicos? | Print the nozzle check? | ¿Imprimir la prueba de inyectores?
        nozzle.ok = Imprimir | Print | Imprimir
        pattern = Padrão do teste | Test pattern | Patrón de prueba
        pattern.tip = O padrão alternativo só existe em alguns modelos | The alternate pattern exists only on some models | El patrón alternativo solo existe en algunos modelos
        pattern.standard = Padrão comum | Standard pattern | Patrón estándar
        pattern.alt = Padrão alternativo | Alternate pattern | Patrón alternativo
        clean.h = Limpeza da cabeça | Head cleaning | Limpieza del cabezal
        clean.p = Gasta tinta, e essa tinta vai para as almofadas. Nem todos os modelos aceitam todas as intensidades. | Uses ink, and that ink goes into the waste pads. Not every model accepts every level. | Gasta tinta, que va a las almohadillas. No todos los modelos aceptan todas las intensidades.
        clean.b = Limpar cabeça… | Clean head… | Limpiar cabezal…
        clean.q = Limpar a cabeça de impressão? | Clean the print head? | ¿Limpiar el cabezal de impresión?
        clean.body = Intensidade: {0}. {1}.\n\nA limpeza gasta tinta e enche um pouco mais as almofadas. | Level: {0}. {1}.\n\nCleaning uses ink and fills the waste pads a little more. | Intensidad: {0}. {1}.\n\nLa limpieza gasta tinta y llena un poco más las almohadillas.
        clean.ok = Limpar | Clean | Limpiar
        level = Intensidade | Level | Intensidad
        level.gentle = Suave | Gentle | Suave
        level.normal = Normal | Normal | Normal
        level.medium = Média | Medium | Media
        level.strong = Forte | Strong | Fuerte
        group = Cores | Colors | Colores
        group.all = Todas as cores | All colors | Todos los colores
        group.black = Só preto | Black only | Solo negro
        group.color = Só coloridas | Colors only | Solo colores
        charge.h = Carga de tinta (Ink Charge) | Ink Charge | Carga de tinta (Ink Charge)
        charge.p = Limpeza muito forte, que gasta muita tinta. Use apenas quando as limpezas normais não resolverem. | A very strong cleaning that uses a lot of ink. Use it only when normal cleanings do not help. | Limpieza muy fuerte que gasta mucha tinta. Úsela solo cuando las limpiezas normales no funcionen.
        charge.b = Carga de tinta (Ink Charge)… | Ink Charge… | Carga de tinta (Ink Charge)…
        charge.q = Fazer a carga de tinta (Ink Charge)? | Run the Ink Charge? | ¿Hacer la carga de tinta (Ink Charge)?
        charge.body = Gasta MUITA tinta e enche bastante as almofadas. Confira se há tinta suficiente em todas as cores. | Uses A LOT of ink and fills the waste pads considerably. Check that every color has enough ink. | Gasta MUCHA tinta y llena bastante las almohadillas. Compruebe que haya tinta suficiente de todos los colores.
        maint.body = Conexão: {0}\nModelo: {1}\n\n{2}\n\nNão desligue a impressora durante o processo. | Connection: {0}\nModel: {1}\n\n{2}\n\nDo not turn the printer off during the process. | Conexión: {0}\nModelo: {1}\n\n{2}\n\nNo apague la impresora durante el proceso.
        maint.done = A impressora terminou. | The printer has finished. | La impresora ha terminado.
        backup.p = Antes de cada gravação, o EWR salva os valores anteriores. Restaurar um backup desfaz o reset: se as almofadas estavam cheias, a impressora voltará a avisar. | EWR saves the previous values before every write. Restoring a backup undoes the reset: if the pads were full, the printer will say so again. | Antes de cada escritura, EWR guarda los valores anteriores. Restaurar una copia deshace el reset: si las almohadillas estaban llenas, la impresora volverá a avisar.
        backup.restore = Restaurar selecionado… | Restore selected… | Restaurar seleccionada…
        backup.refresh = Atualizar lista | Refresh list | Actualizar lista
        backup.open = Abrir pasta | Open folder | Abrir carpeta
        backup.pick = Selecione um backup na lista. | Select a backup from the list. | Seleccione una copia de la lista.
        backup.q = Restaurar este backup? | Restore this backup? | ¿Restaurar esta copia?
        backup.ok = Restaurar | Restore | Restaurar
        backup.body = Modelo: Epson {0}\nNº de série no backup: {1}\nData: {2}\nConexão: {3}\n\nOs contadores voltarão aos valores do backup. Se as almofadas estavam cheias naquela data, a impressora voltará a bloquear até um novo reset. | Model: Epson {0}\nSerial number in the backup: {1}\nDate: {2}\nConnection: {3}\n\nThe counters will return to the backup's values. If the pads were full on that date, the printer will lock again until a new reset. | Modelo: Epson {0}\nNº de serie en la copia: {1}\nFecha: {2}\nConexión: {3}\n\nLos contadores volverán a los valores de la copia. Si las almohadillas estaban llenas en esa fecha, la impresora volverá a bloquearse hasta un nuevo reset.
        backup.done = Backup restaurado e conferido. | Backup restored and verified. | Copia restaurada y verificada.
        backup.skipped = Backup ignorado, {0}: {1} | Backup skipped, {0}: {1} | Copia omitida, {0}: {1}
        backup.file = Backup: {0} | Backup: {0} | Copia de seguridad: {0}
        dump.b = Salvar EEPROM… | Save EEPROM… | Guardar EEPROM…
        dump.tip = Lê toda a memória da impressora e salva em um arquivo. Não altera nada na impressora. | Reads the printer's whole memory and saves it to a file. Changes nothing on the printer. | Lee toda la memoria de la impresora y la guarda en un archivo. No cambia nada en la impresora.
        dump.usb = A cópia da EEPROM só funciona pelo cabo USB. Escolha uma conexão USB em “Impressora”. | Saving the EEPROM only works over a USB cable. Choose a USB connection in “Printer”. | La copia de la EEPROM solo funciona por cable USB. Elija una conexión USB en “Impresora”.
        dump.done = A EEPROM foi salva: {0} valores lidos.\n\nArquivo: {1} | The EEPROM was saved: {0} values read.\n\nFile: {1} | Se guardó la EEPROM: {0} valores leídos.\n\nArchivo: {1}
        dump.restore = Esta é uma cópia da EEPROM. Só os contadores que um reset altera serão restaurados, não a memória inteira. | This is an EEPROM copy. Only the counters a reset changes will be restored, not the whole memory. | Esta es una copia de la EEPROM. Solo se restaurarán los contadores que cambia un reset, no toda la memoria.
        ee.b = Ver EEPROM… | View EEPROM… | Ver EEPROM…
        ee.tip = Mostra uma cópia da EEPROM já salva ou compara duas. Só lê os arquivos, sem usar a impressora. | Shows a saved EEPROM copy or compares two. Only reads the files, without using the printer. | Muestra una copia de la EEPROM ya guardada o compara dos. Solo lee los archivos, sin usar la impresora.
        ee.empty = Ainda não há nenhuma cópia da EEPROM. Clique em “Salvar EEPROM” primeiro. | There is no EEPROM copy yet. Click “Save EEPROM” first. | Todavía no hay ninguna copia de la EEPROM. Haga clic primero en “Guardar EEPROM”.
        ee.title = Cópias da EEPROM | EEPROM copies | Copias de la EEPROM
        ee.copy = Cópia | Copy | Copia
        ee.with = Comparar com | Compare with | Comparar con
        ee.none = Não comparar | Do not compare | No comparar
        ee.find = Procurar | Find | Buscar
        ee.find.tip = Um endereço (48 ou 0x30) ou parte da descrição | An address (48 or 0x30) or part of the description | Una dirección (48 o 0x30) o parte de la descripción
        ee.changed = Só o que mudou | Only what changed | Solo lo que cambió
        ee.close = Fechar | Close | Cerrar
        ee.address = Endereço | Address | Dirección
        ee.purpose = Para que serve | What it is for | Para qué sirve
        ee.partial = incompleta | incomplete | incompleta
        ee.read = {0} de {1} valores lidos. | {0} of {1} values read. | {0} de {1} valores leídos.
        ee.same = Nenhum valor mudou entre as duas cópias. | No value changed between the two copies. | Ningún valor cambió entre las dos copias.
        ee.differ = Valores que mudaram: {0}. | Values that changed: {0}. | Valores que cambiaron: {0}.
        ee.skipped = Sem leitura em uma das cópias, fora da comparação: {0}. | Not read in one of the copies, left out of the comparison: {0}. | Sin leer en una de las copias, fuera de la comparación: {0}.
        ee.others = Atenção: as cópias são de impressoras diferentes. | Note: the copies are from different printers. | Atención: las copias son de impresoras diferentes.
        ee.reset = Outro valor alterado pelo reset | Another value the reset changes | Otro valor que cambia el reset
        ee.ink = Nível de tinta: {0} | Ink level: {0} | Nivel de tinta: {0}
        ee.fatal = Registro de erro fatal | Fatal error record | Registro de error fatal
        ee.first = Data do primeiro uso | Date of first use | Fecha del primer uso
        ee.head_id = Identificação da cabeça de impressão | Print head ID | Identificación del cabezal
        ee.usb_id = Identificação USB | USB ID | Identificación USB
        ee.net_id = Endereço de rede | Network address | Dirección de red
        s.dump = Lendo a EEPROM. Isso pode levar alguns minutos… | Reading the EEPROM. This can take a few minutes… | Leyendo la EEPROM. Puede tardar unos minutos…
        update.text = Saiu o EWR {0} (você usa o {1}). | EWR {0} is out (you use {1}). | Salió EWR {0} (usted usa {1}).
        update.interface = Saiu a versão {0} desta interface (você usa a {1}). | Version {0} of this interface is out (you use {1}). | Salió la versión {0} de esta interfaz (usted usa la {1}).
        update.closing = O programa vai fechar, instalar a versão {0} e abrir de novo sozinho.\n\nSeus backups e preferências serão mantidos. | The program will close, install version {0} and open again by itself.\n\nYour backups and preferences are kept. | El programa se cerrará, instalará la versión {0} y se abrirá de nuevo solo.\n\nSus copias de seguridad y preferencias se conservarán.
        update.q = Atualizar a interface? | Update the interface? | ¿Actualizar la interfaz?
        u.setup = Não foi possível abrir o instalador. Um antivírus pode ter bloqueado. | The installer could not be opened. An antivirus may have blocked it. | No se pudo abrir el instalador. Un antivirus puede haberlo bloqueado.
        update.manual = Para atualizar, baixe o zip do Windows, feche este programa e troque o ewr.exe e o database.json na pasta do programa. | To update, download the Windows zip, close this program and replace ewr.exe and database.json in the program folder. | Para actualizar, descargue el zip de Windows, cierre este programa y reemplace ewr.exe y database.json en la carpeta del programa.
        update.now = Atualizar agora | Update now | Actualizar ahora
        update.done = O EWR foi atualizado para a versão {0}. Seus backups não foram alterados. | EWR was updated to version {0}. Your backups were not changed. | EWR se actualizó a la versión {0}. Sus copias de seguridad no cambiaron.
        update.kept = Você continua com a versão {0}, que não foi alterada. | You still have version {0}, which was not changed. | Sigue con la versión {0}, que no se modificó.
        s.updating = Baixando e verificando a atualização… | Downloading and checking the update… | Descargando y comprobando la actualización…
        u.network = Não foi possível baixar a atualização. Verifique a internet e tente de novo. | The update could not be downloaded. Check the internet connection and try again. | No se pudo descargar la actualización. Compruebe la conexión a internet e inténtelo de nuevo.
        u.hash = O arquivo baixado não confere com o publicado no GitHub e foi descartado. | The downloaded file does not match the one published on GitHub and was discarded. | El archivo descargado no coincide con el publicado en GitHub y se descartó.
        u.content = O arquivo baixado não tem o conteúdo esperado e foi descartado. | The downloaded file does not have the expected contents and was discarded. | El archivo descargado no tiene el contenido esperado y se descartó.
        u.engine = A nova versão não funcionou neste computador ou não é compatível com esta interface. | The new version did not work on this computer or is not compatible with this interface. | La nueva versión no funcionó en este equipo o no es compatible con esta interfaz.
        u.write = Não foi possível trocar os arquivos na pasta do programa. Um antivírus pode ter bloqueado, ou a pasta não permite gravação. | The files in the program folder could not be replaced. An antivirus may have blocked it, or the folder is not writable. | No se pudieron reemplazar los archivos en la carpeta del programa. Un antivirus puede haberlo bloqueado o la carpeta no permite escritura.
        update.open = Ver no GitHub | View on GitHub | Ver en GitHub
        update.close = Agora não | Not now | Ahora no
        target.dump = EEPROM | EEPROM | EEPROM
        target.partial = EEPROM (incompleta) | EEPROM (incomplete) | EEPROM (incompleta)
        target.waste = Almofadas | Waste pads | Almohadillas
        target.ink = Cartuchos | Cartridges | Cartuchos
        target.restore = Restauração | Restore | Restauración
        col.date = Data | Date | Fecha
        col.serial = Nº de série | Serial no. | Nº de serie
        col.type = Tipo | Type | Tipo
        col.file = Arquivo | File | Archivo
        col.item = Item | Item | Elemento
        col.value = Valor | Value | Valor
        info.read = Ler informações | Read information | Leer información
        page.b = Abrir página da impressora | Open printer page | Abrir página de la impresora
        page.tip = Abre no navegador a página de configuração da impressora. Só para impressoras escolhidas pela rede. | Opens the printer's settings page in the browser. Only for printers selected over the network. | Abre en el navegador la página de configuración de la impresora. Solo para impresoras elegidas por la red.
        info.serial = Número de série | Serial number | Número de serie
        info.fatal = Erro fatal registrado ({0}, posição {1}) | Logged fatal error ({0}, slot {1}) | Error fatal registrado ({0}, posición {1})
        kind.printer = impressora | printer | impresora
        kind.scanner = scanner | scanner | escáner
        kind.general = geral | general | general
        none = Não informado | Not reported | No informado
        unread = Não lido | Not read | No leído
        log.copy = Copiar | Copy | Copiar
        log.open = Abrir pasta do ewr_trace.log | Open the ewr_trace.log folder | Abrir la carpeta de ewr_trace.log
        log.project = Página do projeto no GitHub | Project page on GitHub | Página del proyecto en GitHub
        log.project.tip = Para relatar um problema ou ver o código. Retire o número de série antes de publicar um registro. | To report a problem or see the code. Remove the serial number before posting a log. | Para informar un problema o ver el código. Quite el número de serie antes de publicar un registro.
        log.clipboard = A área de transferência está em uso. Tente de novo. | The clipboard is in use. Try again. | El portapapeles está en uso. Inténtelo de nuevo.
        log.models = Não foi possível ler os modelos do database.json: {0} | Could not read the models in database.json: {0} | No se pudieron leer los modelos de database.json: {0}
        auto = Detectar automaticamente | Detect automatically | Detectar automáticamente
        usb.auto = USB (automático) | USB (automatic) | USB (automático)
        usb.n = USB, interface {0}: {1} | USB, interface {0}: {1} | USB, interfaz {0}: {1}
        net = Rede, {0} | Network, {0} | Red, {0}
        unknown.model = modelo desconhecido | unknown model | modelo desconocido
        s.starting = Iniciando… | Starting… | Iniciando…
        s.done = Concluído. | Done. | Completado.
        s.cancelled = Cancelado. | Cancelled. | Cancelado.
        s.failed = Não concluído. | Not completed. | No completado.
        s.nothing = Nada foi gravado. | Nothing was written. | No se escribió nada.
        s.search = Procurando impressoras… | Searching for printers… | Buscando impresoras…
        s.found = Encontrado: {0} conexão(ões) USB e {1} impressora(s) na rede. | Found: {0} USB connection(s) and {1} network printer(s). | Encontrado: {0} conexión(es) USB y {1} impresora(s) en la red.
        s.notfound = Nenhuma impressora encontrada. Conecte e ligue a impressora e clique em “Procurar”. | No printer found. Connect it, turn it on and click “Search”. | No se encontró ninguna impresora. Conéctela, enciéndala y haga clic en “Buscar”.
        s.reading = Lendo a impressora… | Reading the printer… | Leyendo la impresora…
        s.plan = Lendo a impressora antes do reset… | Reading the printer before the reset… | Leyendo la impresora antes del reset…
        s.resetting = Zerando os contadores… | Resetting the counters… | Reiniciando los contadores…
        s.working = A impressora está trabalhando… | The printer is working… | La impresora está trabajando…
        s.checkbackup = Conferindo o backup… | Checking the backup… | Comprobando la copia…
        s.restoring = Restaurando… | Restoring… | Restaurando…
        s.noengine = ewr.exe não encontrado. | ewr.exe not found. | No se encontró ewr.exe.
        noengine = O ewr.exe não foi encontrado.\n\nColoque o EWR-GUI.exe na mesma pasta do ewr.exe e do database.json e abra de novo. | ewr.exe was not found.\n\nPut EWR-GUI.exe in the same folder as ewr.exe and database.json and open it again. | No se encontró ewr.exe.\n\nPonga EWR-GUI.exe en la misma carpeta que ewr.exe y database.json y ábralo de nuevo.
        busy.title = Operação em andamento | Operation in progress | Operación en curso
        busy.body = Aguarde: a impressora está recebendo comandos. Interromper agora pode deixá-la em um estado incompleto. | Please wait: the printer is receiving commands. Stopping now could leave it in an incomplete state. | Espere: la impresora está recibiendo comandos. Interrumpir ahora puede dejarla en un estado incompleto.
        failed.title = Não concluído | Not completed | No completado
        ready.title = Pronto | Done | Listo
        pads.h = Almofadas de tinta residual | Waste ink pads | Almohadillas de tinta residual
        pads.nolimit = {0} (sem limite conhecido) | {0} (no known limit) | {0} (sin límite conocido)
        pads.value = {0}% ({1} de {2}) | {0}% ({1} of {2}) | {0}% ({1} de {2})
        pads.silent = A impressora não respondeu a leitura dos contadores. | The printer did not answer the counter reading. | La impresora no respondió a la lectura de los contadores.
        pads.none = Este modelo não tem um contador que o EWR saiba ler. O aviso da própria impressora indica se as almofadas estão cheias. | This model has no counter EWR can read. The printer's own warning tells whether the pads are full. | Este modelo no tiene un contador que EWR sepa leer. El aviso de la propia impresora indica si las almohadillas están llenas.
        pads.covered = {0}: o reset também zera, mas o nível não pode ser lido. | {0}: the reset clears it too, but its level cannot be read. | {0}: el reset también la reinicia, pero su nivel no se puede leer.
        pad.main = Almofada principal | Main pad | Almohadilla principal
        pad.platen = Almofada da base (platen) | Platen pad | Almohadilla de la base (platen)
        pad.other = Almofada não identificada | Unidentified pad | Almohadilla no identificada
        inks.h = Níveis de tinta | Ink levels | Niveles de tinta
        ink.none = Não informado ({0}) | Not reported ({0}) | No informado ({0})
        p.none = A impressora não informou seu estado. | The printer did not report its state. | La impresora no informó su estado.
        p.state = Estado: {0} | State: {0} | Estado: {0}
        p.error = Aviso: {0} | Warning: {0} | Aviso: {0}
        p.serial = Nº de série: {0} | Serial no.: {0} | Nº de serie: {0}
        p.box = Caixa de manutenção: {0}% livre | Maintenance box: {0}% free | Caja de mantenimiento: {0}% libre
        r.nomodel = O modelo da impressora não foi identificado. Nada foi gravado. | The printer model was not identified. Nothing was written. | No se identificó el modelo de la impresora. No se escribió nada.
        r.head = Modelo: Epson {0}\nConexão: {1}\n{2} | Model: Epson {0}\nConnection: {1}\n{2} | Modelo: Epson {0}\nConexión: {1}\n{2}
        r.ink = Isto NÃO coloca tinta. A impressora passará a informar cartuchos cheios, e imprimir com um cartucho vazio pode danificar a cabeça de impressão. | This does NOT add ink. The printer will report full cartridges, and printing with an empty one can damage the print head. | Esto NO añade tinta. La impresora indicará cartuchos llenos, e imprimir con uno vacío puede dañar el cabezal.
        r.waste = O reset zera só o contador; a tinta continua nas almofadas. Se estiverem encharcadas, limpe-as ou troque-as para evitar vazamento. | The reset clears only the counter; the ink stays in the pads. If they are soaked, clean or replace them to avoid a leak. | El reset solo reinicia el contador; la tinta sigue en las almohadillas. Si están empapadas, límpielas o cámbielas para evitar fugas.
        r.count = Serão gravados {0} valores. | {0} values will be written. | Se escribirán {0} valores.
        r.tail = Um backup será salvo antes. Não desligue a impressora durante o processo. | A backup is saved first. Do not turn the printer off during the process. | Antes se guardará una copia. No apague la impresora durante el proceso.
        r.q.ink = Zerar o nível dos cartuchos? | Reset the cartridge levels? | ¿Reiniciar el nivel de los cartuchos?
        r.q.waste = Zerar os contadores das almofadas? | Reset the waste pad counters? | ¿Reiniciar los contadores de las almohadillas?
        r.done = Reset concluído e conferido. | Reset completed and verified. | Reset completado y verificado.
        r.same = A impressora já tinha esses valores. Nada precisou ser gravado. | The printer already held these values. Nothing had to be written. | La impresora ya tenía esos valores. No fue necesario escribir nada.
        r.partial = A impressora confirmou a gravação, mas nem todos os valores puderam ser lidos de volta. Leia o status depois de religá-la. | The printer acknowledged the write, but not every value could be read back. Read the status after turning it back on. | La impresora confirmó la escritura, pero no se pudieron releer todos los valores. Lea el estado después de reiniciarla.
        r.power = Agora desligue a impressora pelo botão e ligue-a de novo para concluir. | Now turn the printer off with its power button and back on to finish. | Ahora apague la impresora con su botón y vuelva a encenderla para terminar.
        e.detail = Detalhe técnico: {0} | Technical detail: {0} | Detalle técnico: {0}
        e.unknown = A operação não foi concluída. | The operation did not complete. | La operación no se completó.
        e.another_run = Outra execução do EWR já está usando a impressora. Feche-a e tente de novo. | Another EWR run is already using the printer. Close it and try again. | Otra ejecución de EWR ya está usando la impresora. Ciérrela e inténtelo de nuevo.
        e.device_not_found = Nenhuma impressora Epson respondeu. Verifique se ela está ligada e conectada, feche os programas da Epson e cancele os trabalhos na fila de impressão. | No Epson printer answered. Check that it is on and connected, close Epson's programs and cancel the jobs in the print queue. | Ninguna impresora Epson respondió. Compruebe que esté encendida y conectada, cierre los programas de Epson y cancele los trabajos en la cola de impresión.
        e.interface_not_found = Essa conexão USB não existe mais. Clique em “Procurar” novamente. | That USB connection no longer exists. Click “Search” again. | Esa conexión USB ya no existe. Haga clic en “Buscar” de nuevo.
        e.database = O arquivo database.json está ausente ou corrompido. Ele precisa ficar na mesma pasta do ewr.exe. | database.json is missing or corrupted. It must be in the same folder as ewr.exe. | El archivo database.json falta o está dañado. Debe estar en la misma carpeta que ewr.exe.
        e.model_required = Nenhuma impressora foi identificada. Verifique se ela está ligada e conectada. Se estiver, escolha o modelo na lista “Modelo”. | No printer was identified. Check that it is on and connected. If it is, choose the model in the “Model” list. | No se identificó ninguna impresora. Compruebe que esté encendida y conectada. Si lo está, elija el modelo en la lista “Modelo”.
        e.model_unknown = Esse modelo não está no banco de dados. | That model is not in the database. | Ese modelo no está en la base de datos.
        e.model_ambiguous = Esse nome serve para mais de um modelo. Escolha um nome exato na lista. | That name matches more than one model. Choose an exact name from the list. | Ese nombre coincide con más de un modelo. Elija un nombre exacto de la lista.
        e.model_mismatch = O modelo escolhido não é o da impressora conectada. Nada foi gravado. Use “Detectar automaticamente”. | The chosen model is not the connected printer's. Nothing was written. Use “Detect automatically”. | El modelo elegido no es el de la impresora conectada. No se escribió nada. Use “Detectar automáticamente”.
        e.not_supported = Este modelo, ou esta forma de conexão, não permite essa operação. Se estiver usando a rede, tente pelo cabo USB. | This model, or this connection, does not allow that operation. If you are on the network, try a USB cable. | Este modelo, o esta conexión, no permite esa operación. Si usa la red, pruebe con un cable USB.
        e.read_failed = A impressora não respondeu à leitura. Feche os programas da Epson, limpe a fila de impressão, desligue e ligue a impressora e tente de novo. | The printer did not answer. Close Epson's programs, clear the print queue, turn the printer off and on and try again. | La impresora no respondió. Cierre los programas de Epson, vacíe la cola de impresión, apague y encienda la impresora e inténtelo de nuevo.
        e.blocked = Uma verificação de segurança interrompeu a operação. Nada foi gravado. Resolva o problema indicado e tente de novo. | A safety check stopped the operation. Nothing was written. Fix the reported problem and try again. | Una comprobación de seguridad detuvo la operación. No se escribió nada. Resuelva el problema indicado e inténtelo de nuevo.
        e.write_failed = A gravação falhou no meio do caminho, e parte dos valores pode ter sido alterada. Há uma cópia dos valores anteriores na aba Backups, se ela chegou a ser feita. | The write failed partway, and some values may have changed. The previous values are in the Backups tab, if the backup was made. | La escritura falló a mitad de camino y algunos valores pueden haber cambiado. Los valores anteriores están en la pestaña de copias, si llegó a hacerse una.
        e.write_unverified = A impressora aceitou os comandos, mas a leitura de conferência não confirmou os novos valores. Não considere a operação concluída. | The printer accepted the commands, but the read-back did not confirm the new values. Do not treat the operation as complete. | La impresora aceptó los comandos, pero la relectura no confirmó los nuevos valores. No dé la operación por completada.
        e.incomplete_dump = A impressora não respondeu a todas as leituras. O arquivo foi salvo, mas está incompleto e não serve como backup. Tente de novo; se repetir, desligue e ligue a impressora. | The printer did not answer every read. The file was saved, but it is incomplete and is not a backup. Try again; if it repeats, turn the printer off and on. | La impresora no respondió a todas las lecturas. El archivo se guardó, pero está incompleto y no sirve como copia. Inténtelo de nuevo; si se repite, apague y encienda la impresora.
        e.io_error = Não foi possível gravar um arquivo. | A file could not be written. | No se pudo escribir un archivo.
        e.bad_backup = Este backup não pode ser usado nesta impressora. Nada foi gravado. | This backup cannot be used on this printer. Nothing was written. | Esta copia no se puede usar en esta impresora. No se escribió nada.
        e.send_failed = O comando de manutenção não pôde ser enviado ou foi recusado pela impressora. | The maintenance command could not be sent, or the printer refused it. | No se pudo enviar el comando de mantenimiento o la impresora lo rechazó.
        e.not_started = A impressora recebeu o comando, mas não começou a trabalhar. | The printer received the command but did not start working. | La impresora recibió el comando, pero no empezó a trabajar.
        e.printer_error = A impressora informou um erro durante a manutenção. | The printer reported an error during maintenance. | La impresora informó un error durante el mantenimiento.
        e.timed_out = A impressora ainda estava trabalhando quando o tempo de espera acabou. Aguarde ela terminar. | The printer was still working when the wait ended. Let it finish. | La impresora seguía trabajando cuando terminó la espera. Deje que termine.
        e.bad_usage = O ewr.exe recusou o comando. A versão dele pode ser antiga demais para esta interface. | ewr.exe rejected the command. It may be too old for this interface. | ewr.exe rechazó el comando. Puede ser demasiado antiguo para esta interfaz.
        e.start_failed = Não foi possível iniciar o ewr.exe. | ewr.exe could not be started. | No se pudo iniciar ewr.exe.
        e.no_result = O ewr.exe foi interrompido e o resultado é desconhecido. Leia o status antes de tentar de novo. | ewr.exe was interrupted and the outcome is unknown. Read the status before trying again. | ewr.exe se interrumpió y el resultado es desconocido. Lea el estado antes de intentarlo de nuevo.
        stage.database = Carregando banco de dados… | Loading the database… | Cargando la base de datos…
        stage.update = Verificando atualizações… | Checking for updates… | Buscando actualizaciones…
        stage.detect = Detectando a impressora… | Detecting the printer… | Detectando la impresora…
        stage.handshake = Conectando à impressora… | Connecting to the printer… | Conectando con la impresora…
        stage.read = Lendo a impressora… | Reading the printer… | Leyendo la impresora…
        stage.write = Gravando… | Writing… | Escribiendo…
        stage.verify = Conferindo os valores… | Verifying the values… | Verificando los valores…
        stage.commit = Finalizando… | Finishing… | Finalizando…
        st.ERROR = Erro | Error | Error
        st.SELF PRINTING = Imprimindo página interna | Printing an internal page | Imprimiendo página interna
        st.BUSY = Ocupada | Busy | Ocupada
        st.WAITING = Aguardando | Waiting | Esperando
        st.IDLE = Pronta | Ready | Lista
        st.PAUSE = Pausada | Paused | En pausa
        st.INK DRYING = Secando tinta | Ink drying | Secando tinta
        st.CLEANING = Limpando | Cleaning | Limpiando
        st.SHUTDOWN = Desligando | Shutting down | Apagándose
        st.NOZZLE CHECK = Verificando bicos | Nozzle check | Prueba de inyectores
        st.CHARGING = Carregando tinta | Charging ink | Cargando tinta
        st.INIT PAPER = Preparando papel | Preparing paper | Preparando papel
        st.WAIT PAPER INIT = Preparando papel | Preparing paper | Preparando papel
        st.FATAL = Erro fatal | Fatal error | Error fatal
        st.INTERFACE = Erro de interface | Interface error | Error de interfaz
        st.PAPER JAM = Papel atolado | Paper jam | Atasco de papel
        st.INK OUT = Sem tinta | Out of ink | Sin tinta
        st.PAPER OUT = Sem papel | Out of paper | Sin papel
        st.PAPER SIZE = Tamanho de papel incorreto | Wrong paper size | Tamaño de papel incorrecto
        st.PAPER PATH = Erro no caminho do papel | Paper path error | Error en el recorrido del papel
        st.SERVICE REQUEST = Almofadas de tinta cheias (o reset corrige) | Waste ink pads full (the reset fixes this) | Almohadillas llenas (el reset lo corrige)
        st.CARTRIDGE OVERFLOW = Excesso de tinta residual (o reset corrige) | Waste ink overflow (the reset fixes this) | Exceso de tinta residual (el reset lo corrige)
        st.DOUBLE FEED = Duas folhas puxadas juntas | Double feed | Doble alimentación
        st.INK COVER OPEN = Tampa da tinta aberta | Ink cover open | Tapa de tinta abierta
        st.NO MAINTENANCE BOX = Sem caixa de manutenção | No maintenance box | Sin caja de mantenimiento
        st.COVER OPEN = Tampa aberta | Cover open | Tapa abierta
        st.NO TRAY = Sem bandeja | No tray | Sin bandeja
        st.MAINTENANCE BOX COVER OPEN = Tampa da caixa de manutenção aberta | Maintenance box cover open | Tapa de la caja de mantenimiento abierta
        st.SCANNER OPEN = Scanner aberto | Scanner open | Escáner abierto
        st.UNKNOWN = desconhecido | unknown | desconocido
        color.black = Preto | Black | Negro
        color.cyan = Ciano | Cyan | Cian
        color.magenta = Magenta | Magenta | Magenta
        color.yellow = Amarelo | Yellow | Amarillo
        color.light cyan = Ciano claro | Light cyan | Cian claro
        color.light magenta = Magenta claro | Light magenta | Magenta claro
        color.photo black = Preto foto | Photo black | Negro foto
        color.matte black = Preto fosco | Matte black | Negro mate
        color.light black = Preto claro | Light black | Negro claro
        color.gray = Cinza | Gray | Gris
        color.red = Vermelho | Red | Rojo
        color.orange = Laranja | Orange | Naranja
        color.violet = Violeta | Violet | Violeta
        color.blue = Azul | Blue | Azul
        n.total_print_page_counter = Total de páginas impressas | Total pages printed | Total de páginas impresas
        n.total_print_pass_counter = Total de passadas da cabeça | Total head passes | Total de pasadas del cabezal
        n.total_scan_counter = Total de digitalizações | Total scans | Total de escaneos
        n.total_scan_counter_adf = Digitalizações pelo alimentador | Scans from the feeder | Escaneos desde el alimentador
        n.total_print_page_counter_color = Páginas coloridas | Color pages | Páginas en color
        n.total_print_page_counter_mono = Páginas monocromáticas | Monochrome pages | Páginas monocromáticas
        n.total_print_page_counter_black = Páginas em preto | Black pages | Páginas en negro
        n.total_print_page_counter_duplex = Páginas frente e verso | Double-sided pages | Páginas a doble cara
        n.cleaning_counter = Limpezas | Cleanings | Limpiezas
        n.manual_cleaning_counter = Limpezas manuais | Manual cleanings | Limpiezas manuales
        n.timer_cleaning_counter = Limpezas automáticas | Automatic cleanings | Limpiezas automáticas
        n.power_cleaning_counter = Cargas de tinta (Ink Charge) | Ink charges | Cargas de tinta (Ink Charge)
        n.ink_replacement_counter_black = Trocas de tinta: preto | Ink changes: black | Cambios de tinta: negro
        n.ink_replacement_counter_cyan = Trocas de tinta: ciano | Ink changes: cyan | Cambios de tinta: cian
        n.ink_replacement_counter_magenta = Trocas de tinta: magenta | Ink changes: magenta | Cambios de tinta: magenta
        n.ink_replacement_counter_yellow = Trocas de tinta: amarelo | Ink changes: yellow | Cambios de tinta: amarillo
        n.maintenance_box_replacement_counter = Trocas da caixa de manutenção | Maintenance box changes | Cambios de la caja de mantenimiento
        n.abnormal_power_off_counter = Desligamentos incorretos | Abnormal power-offs | Apagados incorrectos
        """;
}
