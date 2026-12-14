global using static LinkHubUpdater.UiText;

using System.Collections.Concurrent;
using System.Globalization;

namespace LinkHubUpdater;

internal static partial class UiText
{
    private static readonly string[] TranslationCodes = ["es", "fr", "de", "it", "cz", "hu", "ja", "kr", "zh-tw"];
    private static readonly Dictionary<string, string[]> Translations = BuildTranslations();
    private static readonly ConcurrentDictionary<string, Func<string>> RenderedText = new(StringComparer.Ordinal);
    private static string _languageCode = "en";
    private static string _systemLanguageCode = "en";
    private static string? _overrideCode;
    private static bool _initialized;

    public static string LanguageCode => _languageCode;
    public static string LanguageSelection => _overrideCode ?? "auto";
    public static string SystemLanguageCode => _systemLanguageCode;

    public static void Initialize()
    {
        _systemLanguageCode = DetectSystemLanguage();
        _overrideCode = ReadSavedLanguage();
        ApplyCulture(_overrideCode ?? _systemLanguageCode);
        _initialized = true;
    }

    public static void SetLanguage(string selection)
    {
        if (!_initialized) _systemLanguageCode = DetectSystemLanguage();
        if (selection == "auto")
            _overrideCode = null;
        else if (IsSupported(selection))
            _overrideCode = selection;
        else
            return;

        ApplyCulture(_overrideCode ?? _systemLanguageCode);
        SaveLanguage(_overrideCode);
        _initialized = true;
    }

    public static string LanguageName(string code) => code switch
    {
        "en" => "English",
        "es" => "Español",
        "fr" => "Français",
        "de" => "Deutsch",
        "it" => "Italiano",
        "cz" => "Čeština",
        "hu" => "Magyar",
        "ja" => "日本語",
        "kr" => "한국어",
        "zh-tw" => "繁體中文",
        "zh-cn" => "简体中文",
        _ => "English"
    };

    public static string L(string chinese, string english)
    {
        string result = Translate(english, chinese);
        Remember(result, () => L(chinese, english));
        return result;
    }

    public static string LF(string chineseFormat, string englishFormat, params object?[] args)
    {
        string format = Translate(englishFormat, chineseFormat);
        string result = string.Format(CultureInfo.InvariantCulture, format, args);
        Remember(result, () => LF(chineseFormat, englishFormat, args));
        return result;
    }

    public static string TranslateExisting(string text)
    {
        if (RenderedText.TryGetValue(text, out var renderer))
            return renderer();

        foreach (var (english, values) in Translations)
        {
            int index = Array.IndexOf(TranslationCodes, _languageCode);
            if (english == text || (index >= 0 && values[index] == text))
                return Translate(english, english);
        }
        return text;
    }

    private static string Translate(string english, string chinese)
    {
        if (!_initialized)
            return CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "zh" ? chinese : english;
        return _languageCode switch
        {
            "zh-cn" => chinese,
            "en" => english,
            _ when Translations.TryGetValue(english, out var values) => values[Array.IndexOf(TranslationCodes, _languageCode)],
            _ => english
        };
    }

    private static void Remember(string text, Func<string> renderer)
    {
        if (RenderedText.Count > 1200) RenderedText.Clear();
        RenderedText[text] = renderer;
    }

    private static bool IsSupported(string code) =>
        code is "en" or "es" or "fr" or "de" or "it" or "cz" or "hu" or "ja" or "kr" or "zh-tw" or "zh-cn";

    private static string DetectSystemLanguage()
    {
        CultureInfo culture = CultureInfo.CurrentUICulture;
        string name = culture.Name;
        if (name.StartsWith("zh", StringComparison.OrdinalIgnoreCase))
        {
            if (name.Contains("Hant", StringComparison.OrdinalIgnoreCase) ||
                culture.Name.EndsWith("-TW", StringComparison.OrdinalIgnoreCase) ||
                culture.Name.EndsWith("-HK", StringComparison.OrdinalIgnoreCase) ||
                culture.Name.EndsWith("-MO", StringComparison.OrdinalIgnoreCase))
                return "zh-tw";
            return "zh-cn";
        }

        string language = culture.TwoLetterISOLanguageName.ToLowerInvariant();
        return language switch
        {
            "en" or "es" or "fr" or "de" or "it" or "hu" or "ja" => language,
            "cs" => "cz",
            "ko" => "kr",
            _ => "en"
        };
    }

    private static void ApplyCulture(string code)
    {
        _languageCode = IsSupported(code) ? code : "en";
        string cultureName = _languageCode switch
        {
            "cz" => "cs-CZ",
            "kr" => "ko-KR",
            "zh-tw" => "zh-TW",
            "zh-cn" => "zh-CN",
            "es" => "es-ES",
            "fr" => "fr-FR",
            "de" => "de-DE",
            "it" => "it-IT",
            "hu" => "hu-HU",
            "ja" => "ja-JP",
            _ => "en-US"
        };
        var culture = CultureInfo.GetCultureInfo(cultureName);
        CultureInfo.CurrentUICulture = culture;
        CultureInfo.DefaultThreadCurrentUICulture = culture;
    }

    private static string? ReadSavedLanguage()
    {
        try
        {
            string path = LanguageSettingsPath();
            if (!File.Exists(path)) return null;
            string code = File.ReadAllText(path).Trim().ToLowerInvariant();
            return IsSupported(code) ? code : null;
        }
        catch (IOException) { return null; }
        catch (UnauthorizedAccessException) { return null; }
    }

    private static void SaveLanguage(string? code)
    {
        try
        {
            string path = LanguageSettingsPath();
            if (code is null)
            {
                if (File.Exists(path)) File.Delete(path);
                return;
            }
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            File.WriteAllText(path, code);
        }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
    }

    private static string LanguageSettingsPath() => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "LinkHubUpdater", "language.txt");

    private static Dictionary<string, string[]> BuildTranslations()
    {
        var result = new Dictionary<string, string[]>(StringComparer.Ordinal);
        void Add(string key, params string[] values)
        {
            if (values.Length != TranslationCodes.Length)
                throw new InvalidOperationException($"Incomplete translation for: {key}");
            result.Add(key, values);
        }

        // Order: Spanish, French, German, Italian, Czech, Hungarian, Japanese, Korean, Traditional Chinese.
        Add("Cancelled: {0}.", "Cancelados: {0}.", "Annulations : {0}.", "Abgebrochen: {0}.", "Annullati: {0}.", "Zrušeno: {0}.", "Megszakítva: {0}.", "キャンセル：{0} 台。", "취소: {0}대.", "已取消 {0} 台。");
        Add("Clean install (uninstall and delete app data)", "Instalación limpia (desinstalar y borrar datos)", "Installation propre (désinstallation et suppression des données)", "Neuinstallation (App und Daten löschen)", "Installazione pulita (disinstalla ed elimina i dati)", "Čistá instalace (odinstaluje aplikaci a smaže data)", "Tiszta telepítés (alkalmazás és adatok törlése)", "クリーンインストール（旧版とアプリデータを削除）", "새로 설치(기존 앱 및 데이터 삭제)", "全新安裝（解除安裝舊版並刪除應用程式資料）");
        Add("Uninstall LinkHub and permanently delete local app data? If installation fails, LinkHub may be unavailable.", "¿Desinstalar LinkHub y borrar definitivamente los datos locales? Si falla la instalación, LinkHub podría no estar disponible.", "Désinstaller LinkHub et supprimer définitivement ses données locales ? En cas d’échec, LinkHub pourrait être indisponible.", "LinkHub deinstallieren und lokale App-Daten dauerhaft löschen? Bei einem Installationsfehler ist LinkHub eventuell nicht verfügbar.", "Disinstallare LinkHub ed eliminare definitivamente i dati locali? Se l’installazione fallisce, LinkHub potrebbe non essere disponibile.", "Odinstalovat LinkHub a trvale smazat místní data? Pokud instalace selže, LinkHub nemusí být dostupný.", "Eltávolítja a LinkHubot és végleg törli a helyi adatokat? Sikertelen telepítés esetén a LinkHub elérhetetlenné válhat.", "LinkHub をアンインストールしてローカルデータを完全に削除しますか？インストールに失敗すると LinkHub が使えなくなる場合があります。", "LinkHub를 제거하고 로컬 데이터를 영구 삭제할까요? 설치 실패 시 LinkHub를 사용할 수 없을 수 있습니다.", "要解除安裝 LinkHub 並永久刪除本機應用程式資料嗎？若安裝失敗，可能無法使用 LinkHub。");
        Add("Clean install requires a verified serial, one user and a non-system app.", "Se requiere un número de serie verificado, un solo usuario y una app que no sea del sistema.", "Numéro de série vérifié, utilisateur unique et application non système requis.", "Verifizierte Seriennummer, nur ein Benutzer und eine Nicht-System-App erforderlich.", "Servono un numero di serie verificato, un solo utente e un’app non di sistema.", "Je nutné ověřené sériové číslo, jediný uživatel a nesystémová aplikace.", "Ellenőrzött sorozatszám, egy felhasználó és nem rendszeralkalmazás szükséges.", "確認済みのシリアル番号、単一ユーザー、システム以外のアプリが必要です。", "확인된 일련번호, 단일 사용자 및 비시스템 앱이 필요합니다.", "全新安裝需要可驗證的序號、單一使用者和非系統應用程式。");
        Add("APK verification failed on device. Nothing removed.", "Error al verificar el APK. No se eliminó nada.", "Échec de vérification de l’APK. Aucun élément supprimé.", "APK-Prüfung fehlgeschlagen. Nichts entfernt.", "Verifica APK non riuscita. Nessuna rimozione.", "Ověření APK selhalo. Nic nebylo odebráno.", "Az APK ellenőrzése sikertelen. Nem történt törlés.", "APK の検証に失敗しました。削除していません。", "APK 검증 실패. 삭제되지 않았습니다.", "裝置端 APK 驗證失敗，未解除安裝。");
        Add("Uninstalling previous version", "Desinstalando la versión anterior", "Désinstallation de l’ancienne version", "Alte Version wird deinstalliert", "Disinstallazione della versione precedente", "Odinstalace předchozí verze", "Korábbi verzió eltávolítása", "旧版をアンインストール中", "이전 버전 제거 중", "正在解除安裝舊版");
        Add("Old app removed. Check the device and reinstall the APK.", "Versión anterior eliminada. Compruebe el dispositivo y reinstale el APK.", "Ancienne version supprimée. Vérifiez l’appareil et réinstallez l’APK.", "Alte App entfernt. Gerät prüfen und APK erneut installieren.", "Vecchia app rimossa. Controlla il dispositivo e reinstalla l’APK.", "Původní aplikace odebrána. Zkontrolujte zařízení a znovu nainstalujte APK.", "A régi alkalmazás törölve. Ellenőrizze az eszközt és telepítse újra az APK-t.", "旧版を削除しました。端末を確認し、APK を再インストールしてください。", "기존 앱이 삭제되었습니다. 기기를 확인하고 APK를 다시 설치하세요.", "舊版已移除，請檢查裝置並重新安裝 APK。");
        Add("Cancelled. Nothing removed.", "Cancelado. No se eliminó nada.", "Annulé. Aucun élément supprimé.", "Abgebrochen. Nichts entfernt.", "Annullato. Nessuna rimozione.", "Zrušeno. Nic nebylo odebráno.", "Megszakítva. Nem történt törlés.", "キャンセルしました。削除していません。", "취소됨. 삭제되지 않았습니다.", "已取消，未解除安裝。");
        Add("LinkHub Updater is already running in this folder.", "LinkHub Updater ya se está ejecutando en esta carpeta.", "LinkHub Updater est déjà en cours d’exécution dans ce dossier.", "LinkHub Updater wird in diesem Ordner bereits ausgeführt.", "LinkHub Updater è già in esecuzione in questa cartella.", "LinkHub Updater už v této složce běží.", "A LinkHub Updater már fut ebben a mappában.", "このフォルダーでは LinkHub Updater がすでに実行中です。", "이 폴더에서 LinkHub Updater가 이미 실행 중입니다.", "此資料夾中的 LinkHub Updater 已在執行。");
        Add("Language", "Idioma", "Langue", "Sprache", "Lingua", "Jazyk", "Nyelv", "言語", "언어", "語言");
        Add("Automatic", "Automático", "Automatique", "Automatisch", "Automatico", "Automaticky", "Automatikus", "自動", "자동", "自動");
        Add("Update file", "Archivo", "Fichier", "Update-Datei", "File aggiornamento", "Soubor aktualizace", "Frissítőfájl", "更新ファイル", "업데이트 파일", "升級檔");
        Add("Select devices", "Seleccionar dispositivos", "Sélectionner les appareils", "Geräte auswählen", "Seleziona dispositivi", "Vybrat zařízení", "Eszközök kiválasztása", "デバイスを選択", "기기 선택", "選取裝置");
        Add("Upgrade & verify", "Actualizar y verificar", "Mettre à jour et vérifier", "Aktualisieren und prüfen", "Aggiorna e verifica", "Aktualizovat a ověřit", "Frissítés és ellenőrzés", "更新と確認", "업데이트 및 확인", "升級與驗證");
        Add("Manual connection", "Conexión manual", "Connexion manuelle", "Manuelle Verbindung", "Connessione manuale", "Ruční připojení", "Kézi csatlakozás", "手動接続", "수동 연결", "手動連線");
        Add("On the device's Wireless debugging screen, enter the IP address and connection port in separate fields. Do not use the pairing port.", "En la pantalla Depuración inalámbrica del dispositivo, introduce la dirección IP y el puerto de conexión en campos separados. No uses el puerto de emparejamiento.", "Sur l’écran Débogage sans fil de l’appareil, saisissez l’adresse IP et le port de connexion dans des champs distincts. N’utilisez pas le port d’association.", "Gib auf dem Bildschirm „Drahtloses Debugging“ des Geräts die IP-Adresse und den Verbindungsport getrennt ein. Verwende nicht den Kopplungsport.", "Nella schermata Debug wireless del dispositivo, inserisci l’indirizzo IP e la porta di connessione nei campi separati. Non usare la porta di associazione.", "Na obrazovce Bezdrátové ladění zařízení zadejte IP adresu a port připojení do samostatných polí. Nepoužívejte párovací port.", "Az eszköz Vezeték nélküli hibakeresés képernyőjén külön mezőbe írd be az IP-címet és a csatlakozási portot. Ne a párosítási portot használd.", "デバイスの「ワイヤレス デバッグ」画面で、IP アドレスと接続ポートを別々に入力してください。ペア設定用ポートは使わないでください。", "기기의 무선 디버깅 화면에서 IP 주소와 연결 포트를 각각 입력하세요. 페어링 포트는 사용하지 마세요.", "請在裝置的「無線偵錯」畫面中分別輸入 IP 位址與連線埠。請勿使用配對連線埠。");
        Add("IP address", "Dirección IP", "Adresse IP", "IP-Adresse", "Indirizzo IP", "IP adresa", "IP-cím", "IP アドレス", "IP 주소", "IP 位址");
        Add("Port", "Puerto", "Port", "Port", "Porta", "Port", "Port", "ポート", "포트", "連線埠");
        Add("Connect", "Conectar", "Connecter", "Verbinden", "Connetti", "Připojit", "Csatlakozás", "接続", "연결", "連線");
        Add("Enter a valid IP address and port (1–65535).", "Introduce una dirección IP y un puerto válidos (1–65535).", "Saisissez une adresse IP et un port valides (1–65535).", "Gib eine gültige IP-Adresse und einen gültigen Port ein (1–65535).", "Inserisci un indirizzo IP e una porta validi (1–65535).", "Zadejte platnou IP adresu a port (1–65535).", "Érvényes IP-címet és portot adj meg (1–65535).", "有効な IP アドレスとポート（1～65535）を入力してください。", "올바른 IP 주소와 포트(1~65535)를 입력하세요.", "請輸入有效的 IP 位址與連接埠（1–65535）。");
        Add("Android APK|*.apk", "Archivo APK de Android|*.apk", "Fichier APK Android|*.apk", "Android-APK-Datei|*.apk", "File APK Android|*.apk", "Soubor Android APK|*.apk", "Android APK-fájl|*.apk", "Android APK ファイル|*.apk", "Android APK 파일|*.apk", "Android APK 檔案|*.apk");
        Add("Only load LinkHub APKs from a trusted source. Continue with this file?", "Carga solo APK de LinkHub de una fuente de confianza. ¿Quieres continuar con este archivo?", "Ne chargez que des APK LinkHub provenant d’une source fiable. Continuer avec ce fichier ?", "Lade nur LinkHub-APKs aus einer vertrauenswürdigen Quelle. Mit dieser Datei fortfahren?", "Carica solo APK LinkHub da una fonte attendibile. Continuare con questo file?", "Načítejte pouze APK LinkHub z důvěryhodného zdroje. Pokračovat s tímto souborem?", "Csak megbízható forrásból származó LinkHub APK-t tölts be. Folytatod ezzel a fájllal?", "信頼できる提供元の LinkHub APK のみを読み込んでください。このファイルを続行しますか？", "신뢰할 수 있는 출처의 LinkHub APK만 불러오세요. 이 파일로 계속할까요?", "請只載入來自可信來源的 LinkHub APK。要繼續使用此檔案嗎？");
        Add("Update in progress. Please wait.", "La actualización está en curso. Espera.", "Mise à jour en cours. Veuillez patienter.", "Update läuft. Bitte warten.", "Aggiornamento in corso. Attendere.", "Probíhá aktualizace. Počkejte prosím.", "A frissítés folyamatban van. Kérlek, várj.", "更新中です。しばらくお待ちください。", "업데이트 중입니다. 잠시 기다려 주세요.", "更新正在進行，請稍候。");
        Add("○  Checking wireless debugging connections…", "○  Buscando conexiones de depuración inalámbrica…", "○  Vérification des connexions de débogage sans fil…", "○  Suche nach WLAN-Debugging-Verbindungen…", "○  Ricerca delle connessioni di debug wireless…", "○  Bezdrátová ladicí připojení se kontrolují…", "○  Vezeték nélküli hibakeresési kapcsolatok keresése…", "○  ワイヤレス デバッグ接続を確認しています…", "○  무선 디버깅 연결 확인 중…", "○  正在檢查無線偵錯連線…");
        Add("Switch to TCP debugging on port 5555 after updating", "Cambiar a depuración TCP en el puerto 5555 después de actualizar", "Activer le débogage TCP sur le port 5555 après la mise à jour", "Nach dem Update TCP-Debugging auf Port 5555 aktivieren", "Passa al debug TCP sulla porta 5555 dopo l’aggiornamento", "Po aktualizaci přepnout na ladění TCP na portu 5555", "Frissítés után váltás TCP-hibakeresésre az 5555-ös porton", "更新後にポート 5555 の TCP デバッグに切り替える", "업데이트 후 포트 5555에서 TCP 디버깅으로 전환", "更新後切換為連接埠 5555 的 TCP 偵錯");
        Add("Port 5555 uses legacy TCP debugging. Persistence after a reboot depends on the firmware.", "El puerto 5555 usa la depuración TCP clásica. Que siga activo tras reiniciar depende del firmware.", "Le port 5555 utilise le débogage TCP classique. Son maintien après redémarrage dépend du micrologiciel.", "Port 5555 verwendet das herkömmliche TCP-Debugging. Ob es nach einem Neustart aktiv bleibt, hängt von der Firmware ab.", "La porta 5555 usa il debug TCP tradizionale. La persistenza dopo il riavvio dipende dal firmware.", "Port 5555 používá starší ladění TCP. Zachování po restartu závisí na firmwaru.", "Az 5555-ös port régi TCP-hibakeresést használ. Újraindítás utáni állapota a firmware-től függ.", "ポート 5555 は従来の TCP デバッグを使用します。再起動後も有効かどうかはファームウェアによります。", "포트 5555는 기존 TCP 디버깅을 사용합니다. 재부팅 후에도 유지되는지는 펌웨어에 따라 다릅니다.", "連接埠 5555 使用舊式 TCP 偵錯。重新啟動後是否保留由韌體決定。");
        Add("Select all", "Seleccionar todo", "Tout sélectionner", "Alle auswählen", "Seleziona tutto", "Vybrat vše", "Összes kijelölése", "すべて選択", "모두 선택", "全選");
        Add("Setup guide", "Guía de configuración", "Guide d’installation", "Einrichtungsanleitung", "Guida alla configurazione", "Průvodce nastavením", "Beállítási útmutató", "設定ガイド", "설정 안내", "設定圖文說明");
        Add("Install local APK", "Instalar APK local", "Installer un APK local", "Lokale APK installieren", "Installa APK locale", "Nainstalovat místní APK", "Helyi APK telepítése", "ローカル APK をインストール", "로컬 APK 설치", "安裝本機 APK");
        Add("Select", "Seleccionar", "Sélection", "Auswahl", "Seleziona", "Vybrat", "Kijelölés", "選択", "선택", "選取");
        Add("IP and port", "IP y puerto", "IP et port", "IP und Port", "IP e porta", "IP a port", "IP-cím és port", "IP とポート", "IP 및 포트", "IP 位址與連接埠");
        Add("Versions", "Versiones", "Versions", "Versionen", "Versioni", "Verze", "Verziók", "バージョン", "버전", "版本");
        Add("Status", "Estado", "État", "Status", "Stato", "Stav", "Állapot", "状態", "상태", "狀態");
        Add("○  Prepare update", "○  Preparar actualización", "○  Préparer la mise à jour", "○  Update vorbereiten", "○  Prepara aggiornamento", "○  Připravit aktualizaci", "○  Frissítés előkészítése", "○  更新ファイルを準備", "○  업데이트 준비", "○  準備更新檔");
        Add("✓  Update ready (version {0})", "✓  Actualización lista (versión {0})", "✓  Mise à jour prête (version {0})", "✓  Update bereit (Version {0})", "✓  Aggiornamento pronto (versione {0})", "✓  Aktualizace připravena (verze {0})", "✓  Frissítés kész ({0}. verzió)", "✓  更新ファイル準備完了（バージョン {0}）", "✓  업데이트 준비 완료(버전 {0})", "✓  更新檔已就緒（版本 {0}）");
        Add("○  Connect devices", "○  Conectar dispositivos", "○  Connecter les appareils", "○  Geräte verbinden", "○  Connetti dispositivi", "○  Připojit zařízení", "○  Eszközök csatlakoztatása", "○  デバイスを接続", "○  기기 연결", "○  連線裝置");
        Add("✓  Connected devices ({0})", "✓  Dispositivos conectados ({0})", "✓  Appareils connectés ({0})", "✓  Geräte verbunden ({0})", "✓  Dispositivi connessi ({0})", "✓  Připojená zařízení ({0})", "✓  Csatlakoztatott eszközök ({0})", "✓  接続済みデバイス（{0} 台）", "✓  연결된 기기({0}대)", "✓  已連線裝置（{0} 台）");
        Add("○  Check versions", "○  Comprobar versiones", "○  Vérifier les versions", "○  Versionen prüfen", "○  Controlla versioni", "○  Zkontrolovat verze", "○  Verziók ellenőrzése", "○  バージョンを確認", "○  버전 확인", "○  檢查版本");
        Add("✓  Version check passed ({0} > {1})", "✓  Versión comprobada ({0} > {1})", "✓  Vérification réussie ({0} > {1})", "✓  Versionsprüfung bestanden ({0} > {1})", "✓  Verifica versione superata ({0} > {1})", "✓  Kontrola verze úspěšná ({0} > {1})", "✓  Verzióellenőrzés sikeres ({0} > {1})", "✓  バージョン確認済み（{0} > {1}）", "✓  버전 확인 통과({0} > {1})", "✓  版本檢查通過（{0} > {1}）");
        Add("✓  Version check passed for {0} devices. See the table for details.", "✓  Versión comprobada en {0} dispositivos. Consulta la tabla.", "✓  Versions vérifiées pour {0} appareils. Consultez le tableau.", "✓  Version für {0} Geräte geprüft. Details in der Tabelle.", "✓  Versione verificata per {0} dispositivi. Vedi la tabella.", "✓  Verze ověřena u {0} zařízení. Podrobnosti najdete v tabulce.", "✓  {0} eszköz verziója ellenőrizve. Részletek a táblázatban.", "✓  {0} 台のバージョンを確認しました。詳細は一覧をご覧ください。", "✓  기기 {0}대의 버전을 확인했습니다. 자세한 내용은 표를 확인하세요.", "✓  已檢查 {0} 台裝置的版本。詳細資訊請見清單。");
        Add("Connect device manually", "Conectar dispositivo manualmente", "Connecter un appareil manuellement", "Gerät manuell verbinden", "Connetti dispositivo manualmente", "Připojit zařízení ručně", "Eszköz kézi csatlakoztatása", "デバイスを手動で接続", "기기 수동 연결", "手動連線裝置");
        Add("Download again", "Descargar de nuevo", "Télécharger à nouveau", "Erneut herunterladen", "Scarica di nuovo", "Stáhnout znovu", "Újra letöltés", "再ダウンロード", "다시 다운로드", "重新下載");
        Add("Rescan", "Volver a buscar", "Relancer la recherche", "Erneut suchen", "Ripeti scansione", "Znovu vyhledat", "Újra keresés", "再スキャン", "다시 검색", "重新掃描");
        Add("Continue", "Continuar", "Continuer", "Weiter", "Continua", "Pokračovat", "Folytatás", "続行", "계속", "繼續");
        Add("Update", "Actualizar", "Mettre à jour", "Aktualisieren", "Aggiorna", "Aktualizovat", "Frissítés", "更新", "업데이트", "升級");
        Add("Updating", "Actualizando", "Mise à jour", "Wird aktualisiert", "Aggiornamento", "Aktualizace", "Frissítés", "更新中", "업데이트 중", "升級中");
        Add("Close", "Cerrar", "Fermer", "Schließen", "Chiudi", "Zavřít", "Bezárás", "閉じる", "닫기", "關閉");
        Add("Previous", "Anterior", "Précédent", "Zurück", "Precedente", "Předchozí", "Előző", "前へ", "이전", "上一步");
        Add("Next", "Siguiente", "Suivant", "Weiter", "Successivo", "Další", "Következő", "次へ", "다음", "下一步");
        Add("Done", "Hecho", "Terminé", "Fertig", "Fine", "Hotovo", "Kész", "完了", "완료", "已完成");
        Add("Connect your PC and LinkHub to the same local network and turn on Wireless debugging. The app discovers devices automatically; you can also enter the IP and port manually.\nClick Setup guide for illustrated instructions.", "Conecta el PC y LinkHub a la misma red local y activa Depuración inalámbrica. La aplicación detecta los dispositivos automáticamente; también puedes introducir la IP y el puerto manualmente.\nPulsa Guía de configuración para ver las instrucciones ilustradas.", "Connectez le PC et LinkHub au même réseau local et activez le débogage sans fil. L’application détecte automatiquement les appareils ; vous pouvez aussi saisir l’adresse IP et le port.\nCliquez sur Guide d’installation pour afficher les instructions illustrées.", "Verbinde PC und LinkHub mit demselben lokalen Netzwerk und aktiviere WLAN-Debugging. Die App erkennt Geräte automatisch; IP und Port können auch manuell eingegeben werden.\nKlicke auf Einrichtungsanleitung für die bebilderte Anleitung.", "Collega il PC e LinkHub alla stessa rete locale e attiva il debug wireless. L’app rileva automaticamente i dispositivi; puoi anche inserire manualmente IP e porta.\nFai clic su Guida alla configurazione per le istruzioni illustrate.", "Připojte počítač a LinkHub ke stejné místní síti a zapněte bezdrátové ladění. Aplikace zařízení vyhledá automaticky; IP adresu a port můžete zadat i ručně.\nObrázkový návod otevřete kliknutím na Průvodce nastavením.", "Csatlakoztasd a PC-t és a LinkHubot ugyanahhoz a helyi hálózathoz, és kapcsold be a vezeték nélküli hibakeresést. Az alkalmazás automatikusan megkeresi az eszközöket; az IP-cím és a port kézzel is megadható.\nA képes útmutatóhoz kattints a Beállítási útmutató gombra.", "PC と LinkHub を同じローカルネットワークに接続し、ワイヤレス デバッグを有効にしてください。デバイスは自動検出されます。IP とポートを手動で入力することもできます。\n図解手順は「設定ガイド」をクリックしてください。", "PC와 LinkHub를 같은 로컬 네트워크에 연결하고 무선 디버깅을 켜세요. 앱이 기기를 자동으로 검색하며 IP와 포트를 직접 입력할 수도 있습니다.\n그림 설명을 보려면 설정 안내를 누르세요.", "請讓電腦與 LinkHub 連線至同一個區域網路，並開啟無線偵錯。軟體會自動搜尋裝置，也可手動輸入 IP 位址與連接埠。\n按一下「設定圖文說明」查看步驟。");
        Add("Check the IP addresses and ports. Select devices to update.", "Comprueba las direcciones IP y los puertos. Selecciona los dispositivos que quieras actualizar.", "Vérifiez les adresses IP et les ports. Sélectionnez les appareils à mettre à jour.", "Prüfe IP-Adressen und Ports. Wähle die zu aktualisierenden Geräte aus.", "Controlla indirizzi IP e porte. Seleziona i dispositivi da aggiornare.", "Zkontrolujte IP adresy a porty. Vyberte zařízení k aktualizaci.", "Ellenőrizd az IP-címeket és portokat. Válaszd ki a frissítendő eszközöket.", "IP アドレスとポートを確認し、更新するデバイスを選択してください。", "IP 주소와 포트를 확인하고 업데이트할 기기를 선택하세요.", "確認裝置的 IP 位址與連接埠，並勾選要升級的裝置。");
        Add("Keep your PC and LinkHub connected to the network.", "Mantén el PC y LinkHub conectados a la red.", "Gardez le PC et LinkHub connectés au réseau.", "Lass PC und LinkHub mit dem Netzwerk verbunden.", "Mantieni PC e LinkHub connessi alla rete.", "Ponechte počítač a LinkHub připojené k síti.", "Tartsd a PC-t és a LinkHubot hálózaton.", "PC と LinkHub のネットワーク接続を維持してください。", "PC와 LinkHub의 네트워크 연결을 유지하세요.", "請保持電腦與 LinkHub 的網路連線。");
        Add("Review the result for each LinkHub.", "Revisa el resultado de cada LinkHub.", "Consultez le résultat de chaque LinkHub.", "Prüfe das Ergebnis für jedes LinkHub.", "Controlla il risultato di ogni LinkHub.", "Zkontrolujte výsledek každého zařízení LinkHub.", "Ellenőrizd minden LinkHub eredményét.", "各 LinkHub の結果を確認してください。", "각 LinkHub의 결과를 확인하세요.", "查看各台 LinkHub 的升級結果。");
        Add("○  No devices found. Retrying automatically; manual connection is also available.", "○  No se encontraron dispositivos. Se volverá a buscar; también puedes conectar manualmente.", "○  Aucun appareil trouvé. Nouvelle tentative automatique ; la connexion manuelle est aussi possible.", "○  Keine Geräte gefunden. Erneute Suche läuft; manuelles Verbinden ist ebenfalls möglich.", "○  Nessun dispositivo trovato. Nuovo tentativo automatico; puoi anche connetterti manualmente.", "○  Zařízení nenalezena. Automatické hledání se zopakuje; lze se připojit i ručně.", "○  Nem található eszköz. Az automatikus keresés újraindul; kézzel is csatlakozhatsz.", "○  デバイスが見つかりません。自動で再試行します。手動接続もできます。", "○  기기를 찾지 못했습니다. 자동으로 다시 검색합니다. 수동 연결도 가능합니다.", "○  找不到裝置，軟體會自動重試；也可以手動連線。");
        Add("✓  Connected to {0} · {1}", "✓  Conectado a {0} · {1}", "✓  Connecté à {0} · {1}", "✓  Mit {0} verbunden · {1}", "✓  Connesso a {0} · {1}", "✓  Připojeno k {0} · {1}", "✓  Csatlakoztatva: {0} · {1}", "✓  {0} に接続 · {1}", "✓  {0} 연결됨 · {1}", "✓  已連線至 {0} · {1}");
        Add("✓  LinkHub devices found ({0})", "✓  Dispositivos LinkHub encontrados ({0})", "✓  Appareils LinkHub trouvés ({0})", "✓  LinkHub-Geräte gefunden ({0})", "✓  Dispositivi LinkHub trovati ({0})", "✓  Nalezena zařízení LinkHub ({0})", "✓  Megtalált LinkHub eszközök ({0})", "✓  LinkHub デバイスを {0} 台検出", "✓  LinkHub 기기 {0}대 발견", "✓  找到 {0} 台 LinkHub");
        Add("○  Automatic discovery failed temporarily. Retrying; manual connection is also available.", "○  Falló temporalmente la detección automática. Se volverá a intentar; también puedes conectar manualmente.", "○  Échec temporaire de la détection automatique. Nouvelle tentative ; la connexion manuelle est aussi possible.", "○  Automatische Erkennung vorübergehend fehlgeschlagen. Neuer Versuch; manuelles Verbinden ist möglich.", "○  Rilevamento automatico temporaneamente non riuscito. Nuovo tentativo; puoi anche connetterti manualmente.", "○  Automatické vyhledávání dočasně selhalo. Proběhne další pokus; lze se připojit i ručně.", "○  Az automatikus keresés átmenetileg nem sikerült. Újrapróbáljuk; kézzel is csatlakozhatsz.", "○  自動検出に一時的に失敗しました。再試行します。手動接続もできます。", "○  자동 검색에 일시적으로 실패했습니다. 다시 시도합니다. 수동 연결도 가능합니다.", "○  自動搜尋暫時失敗，軟體會重試；也可以手動連線。");
        Add("Checking local APK…", "Comprobando el APK local…", "Vérification de l’APK local…", "Lokale APK wird geprüft…", "Verifica dell’APK locale…", "Místní APK se kontroluje…", "Helyi APK ellenőrzése…", "ローカル APK を確認中…", "로컬 APK 확인 중…", "正在檢查本機 APK…");
        Add("Comparing the cached APK with the server…", "Comparando el APK en caché con el servidor…", "Comparaison de l’APK en cache avec le serveur…", "APK im Cache wird mit dem Server verglichen…", "Confronto dell’APK nella cache con il server…", "APK v mezipaměti se porovnává se serverem…", "A gyorsítótárban lévő APK összehasonlítása a szerverrel…", "キャッシュ内の APK とサーバーを照合中…", "캐시 APK와 서버 파일 비교 중…", "正在比對快取中的 APK 與伺服器檔案…");
        Add("Checking update", "Comprobando actualización", "Vérification de la mise à jour", "Update wird geprüft", "Verifica aggiornamento", "Kontrola aktualizace", "Frissítés ellenőrzése", "更新を確認中", "업데이트 확인", "正在檢查更新");
        Add("Downloading {0}%   ·   {1}", "Descargando {0}%   ·   {1}", "Téléchargement {0}%   ·   {1}", "Download {0}%   ·   {1}", "Download {0}%   ·   {1}", "Stahování {0}%   ·   {1}", "Letöltés: {0}%   ·   {1}", "ダウンロード {0}%   ·   {1}", "다운로드 {0}%   ·   {1}", "下載 {0}%   ·   {1}");
        Add("Downloaded {0}", "Descargado: {0}", "Téléchargé : {0}", "Heruntergeladen: {0}", "Scaricato: {0}", "Staženo: {0}", "Letöltve: {0}", "ダウンロード済み {0}", "다운로드됨 {0}", "已下載 {0}");
        Add("The server did not report a file size.", "El servidor no indicó el tamaño del archivo.", "Le serveur n’a pas indiqué la taille du fichier.", "Der Server hat keine Dateigröße angegeben.", "Il server non ha indicato la dimensione del file.", "Server neoznámil velikost souboru.", "A szerver nem adta meg a fájlméretet.", "サーバーからファイルサイズが通知されませんでした。", "서버가 파일 크기를 알려주지 않았습니다.", "伺服器未提供檔案大小。");
        Add("Downloading update…", "Descargando actualización…", "Téléchargement de la mise à jour…", "Update wird heruntergeladen…", "Download dell’aggiornamento…", "Stahování aktualizace…", "Frissítés letöltése…", "更新ファイルをダウンロード中…", "업데이트 다운로드 중…", "正在下載升級檔…");
        Add("Local APK loaded", "APK local cargado", "APK local chargé", "Lokale APK geladen", "APK locale caricato", "Místní APK načteno", "Helyi APK betöltve", "ローカル APK を読み込みました", "로컬 APK를 불러왔습니다", "本機 APK 已載入");
        Add("Cache verified 100%", "Caché verificada al 100%", "Cache vérifié à 100 %", "Cache zu 100 % geprüft", "Cache verificata al 100%", "Mezipaměť ověřena na 100 %", "Gyorsítótár ellenőrizve: 100%", "キャッシュ検証 100%", "캐시 검증 100%", "快取驗證 100%");
        Add("Downloaded 100%", "Descarga completada al 100%", "Téléchargement terminé à 100 %", "Download abgeschlossen: 100 %", "Download completato al 100%", "Staženo 100 %", "Letöltve: 100%", "ダウンロード 100%", "다운로드 100%", "下載 100%");
        Add("The cached APK matches the server. Continue after a device is discovered, or connect manually.", "El APK en caché coincide con el servidor. Continúa cuando se detecte un dispositivo o conéctate manualmente.", "L’APK en cache correspond au serveur. Continuez après la détection d’un appareil ou connectez-vous manuellement.", "Die APK im Cache stimmt mit dem Server überein. Fahre nach der Geräteerkennung fort oder verbinde manuell.", "L’APK nella cache corrisponde al server. Continua quando viene rilevato un dispositivo oppure connettiti manualmente.", "APK v mezipaměti odpovídá serveru. Pokračujte po nalezení zařízení nebo se připojte ručně.", "A gyorsítótárban lévő APK megegyezik a szerveren találhatóval. Folytasd az eszköz észlelése után, vagy csatlakozz kézzel.", "キャッシュ内の APK はサーバー上のファイルと一致します。デバイス検出後に続行するか、手動で接続してください。", "캐시 APK가 서버 파일과 일치합니다. 기기가 검색된 후 계속하거나 수동으로 연결하세요.", "快取 APK 與伺服器檔案一致。裝置搜尋完成後按「繼續」，或手動連線。");
        Add("APK saved to Cache. Continue after a device is discovered, or connect manually.", "APK guardado en la caché. Continúa cuando se detecte un dispositivo o conéctate manualmente.", "APK enregistré dans le cache. Continuez après la détection d’un appareil ou connectez-vous manuellement.", "APK im Cache gespeichert. Fahre nach der Geräteerkennung fort oder verbinde manuell.", "APK salvato nella cache. Continua quando viene rilevato un dispositivo oppure connettiti manualmente.", "APK uloženo do mezipaměti. Pokračujte po nalezení zařízení nebo se připojte ručně.", "Az APK mentve a gyorsítótárba. Folytasd az eszköz észlelése után, vagy csatlakozz kézzel.", "APK をキャッシュに保存しました。デバイス検出後に続行するか、手動で接続してください。", "APK를 캐시에 저장했습니다. 기기가 검색된 후 계속하거나 수동으로 연결하세요.", "APK 已儲存至快取。裝置搜尋完成後按「繼續」，或手動連線。");
        Add("Cannot read this APK. Check file permissions.", "No se puede leer este APK. Comprueba los permisos del archivo.", "Impossible de lire cet APK. Vérifiez les autorisations du fichier.", "Diese APK kann nicht gelesen werden. Prüfe die Dateiberechtigungen.", "Impossibile leggere questo APK. Controlla le autorizzazioni del file.", "Tento soubor APK nelze přečíst. Zkontrolujte oprávnění.", "Az APK nem olvasható. Ellenőrizd a fájl engedélyeit.", "この APK を読み込めません。ファイルのアクセス許可を確認してください。", "APK를 읽을 수 없습니다. 파일 권한을 확인하세요.", "無法讀取此 APK，請檢查檔案權限。");
        Add("Cannot write to Cache. Extract the entire ZIP to a writable folder and try again.", "No se puede escribir en la caché. Extrae todo el ZIP en una carpeta con permisos de escritura y vuelve a intentarlo.", "Impossible d’écrire dans le cache. Extrayez tout le ZIP dans un dossier accessible en écriture, puis réessayez.", "Der Cache ist nicht beschreibbar. Entpacke das gesamte ZIP in einen beschreibbaren Ordner und versuche es erneut.", "Impossibile scrivere nella cache. Estrai l’intero ZIP in una cartella scrivibile e riprova.", "Do mezipaměti nelze zapisovat. Rozbalte celý ZIP do zapisovatelné složky a zkuste to znovu.", "A gyorsítótár nem írható. Csomagold ki a teljes ZIP-et egy írható mappába, majd próbáld újra.", "キャッシュに書き込めません。ZIP 全体を書き込み可能なフォルダーに展開して、もう一度お試しください。", "캐시에 쓸 수 없습니다. ZIP 전체를 쓰기 가능한 폴더에 압축 해제한 뒤 다시 시도하세요.", "無法寫入快取。請將整個 ZIP 解壓縮至可寫入的資料夾後重試。");
        Add("Request timed out. Try again.", "La solicitud agotó el tiempo de espera. Vuelve a intentarlo.", "Délai d’attente dépassé. Réessayez.", "Zeitüberschreitung. Versuche es erneut.", "Richiesta scaduta. Riprova.", "Vypršel časový limit požadavku. Zkuste to znovu.", "A kérés túllépte az időkorlátot. Próbáld újra.", "通信がタイムアウトしました。もう一度お試しください。", "요청 시간이 초과되었습니다. 다시 시도하세요.", "檢查或下載逾時，請重試。");
        Add("Update file unavailable", "Archivo de actualización no disponible", "Fichier de mise à jour indisponible", "Update-Datei nicht verfügbar", "File di aggiornamento non disponibile", "Soubor aktualizace není dostupný", "A frissítőfájl nem érhető el", "更新ファイルを利用できません", "업데이트 파일을 사용할 수 없습니다", "升級檔尚未就緒");
        Add("Connecting to the specified device…", "Conectando al dispositivo indicado…", "Connexion à l’appareil indiqué…", "Verbindung mit dem angegebenen Gerät…", "Connessione al dispositivo specificato…", "Připojování k zadanému zařízení…", "Csatlakozás a megadott eszközhöz…", "指定したデバイスに接続中…", "지정한 기기에 연결 중…", "正在連線至指定裝置…");
        Add("Connecting", "Conectando", "Connexion", "Verbindung wird hergestellt", "Connessione", "Připojování", "Csatlakozás", "接続中", "연결 중", "正在連線");
        Add("✓  Manually connected devices ({0})", "✓  Dispositivos conectados manualmente ({0})", "✓  Appareils connectés manuellement ({0})", "✓  Manuell verbundene Geräte ({0})", "✓  Dispositivi connessi manualmente ({0})", "✓  Ručně připojená zařízení ({0})", "✓  Kézzel csatlakoztatott eszközök ({0})", "✓  手動接続したデバイス（{0} 台）", "✓  수동 연결된 기기({0}대)", "✓  手動連線裝置（{0} 台）");
        Add("Manual connection failed. Check the IP, port and device authorization.", "Falló la conexión manual. Comprueba la IP, el puerto y la autorización del dispositivo.", "Échec de la connexion manuelle. Vérifiez l’adresse IP, le port et l’autorisation de l’appareil.", "Manuelle Verbindung fehlgeschlagen. Prüfe IP, Port und Geräteautorisierung.", "Connessione manuale non riuscita. Controlla IP, porta e autorizzazione del dispositivo.", "Ruční připojení selhalo. Zkontrolujte IP adresu, port a oprávnění zařízení.", "A kézi csatlakozás nem sikerült. Ellenőrizd az IP-címet, a portot és az eszköz engedélyezését.", "手動接続に失敗しました。IP アドレス、ポート、デバイスの認証を確認してください。", "수동 연결에 실패했습니다. IP, 포트, 기기 인증을 확인하세요.", "手動連線失敗，請檢查 IP 位址、連接埠及裝置授權。");
        Add("Waiting for update", "Esperando actualización", "En attente de mise à jour", "Warte auf Update", "In attesa dell’aggiornamento", "Čekání na aktualizaci", "Frissítésre vár", "更新ファイルを待機中", "업데이트 대기 중", "等待升級檔");
        Add("Update ready", "Actualización lista", "Mise à jour prête", "Update bereit", "Aggiornamento pronto", "Aktualizace připravena", "Frissítés kész", "更新ファイル準備完了", "업데이트 준비 완료", "升級檔已就緒");
        Add("Discovering devices and reading installed versions…", "Buscando dispositivos y leyendo las versiones instaladas…", "Recherche des appareils et lecture des versions installées…", "Geräte werden gesucht und installierte Versionen gelesen…", "Ricerca dei dispositivi e lettura delle versioni installate…", "Vyhledávání zařízení a načítání nainstalovaných verzí…", "Eszközök keresése és a telepített verziók beolvasása…", "デバイスを検出し、インストール済みのバージョンを確認中…", "기기 검색 및 설치된 버전 확인 중…", "正在搜尋裝置並讀取已安裝版本…");
        Add("Scanning", "Buscando", "Recherche", "Suche", "Scansione", "Vyhledávání", "Keresés", "スキャン中", "검색 중", "正在掃描");
        Add("Ready to update", "Listo para actualizar", "Prêt à mettre à jour", "Update bereit", "Pronto per l’aggiornamento", "Připraveno k aktualizaci", "Frissítésre kész", "更新可能", "업데이트 가능", "可以升級");
        Add("Already up to date or newer", "Ya está actualizado o tiene una versión más reciente", "Déjà à jour ou version plus récente", "Bereits aktuell oder neuer", "Già aggiornato o versione più recente", "Již aktuální nebo novější", "Már naprakész vagy újabb", "現在のバージョンは同じか新しいです", "이미 최신 버전이거나 더 최신입니다", "目前版本已達或高於升級包");
        Add("No devices connected. Use Manual connection to enter an IP and port.", "No hay dispositivos conectados. Usa Conexión manual para introducir una IP y un puerto.", "Aucun appareil connecté. Utilisez Connexion manuelle pour saisir une adresse IP et un port.", "Keine Geräte verbunden. Gib über Manuelle Verbindung IP und Port ein.", "Nessun dispositivo connesso. Usa Connessione manuale per inserire IP e porta.", "Nejsou připojena žádná zařízení. Zadejte IP adresu a port pomocí Ručního připojení.", "Nincs csatlakoztatott eszköz. Add meg az IP-címet és a portot a Kézi csatlakozás gombbal.", "デバイスが接続されていません。「手動接続」で IP アドレスとポートを入力してください。", "연결된 기기가 없습니다. 수동 연결에서 IP와 포트를 입력하세요.", "尚未連線裝置。請使用「手動連線」輸入 IP 位址與連接埠。");
        Add("Manually connected LinkHub devices ({0})", "Dispositivos LinkHub conectados ({0})", "Appareils LinkHub connectés ({0})", "Verbundene LinkHub-Geräte ({0})", "Dispositivi LinkHub connessi ({0})", "Připojená zařízení LinkHub ({0})", "Csatlakoztatott LinkHub eszközök ({0})", "接続済み LinkHub デバイス（{0} 台）", "연결된 LinkHub 기기({0}대)", "已連線 {0} 台 LinkHub");
        Add("Updating {0} device(s)…", "Actualizando {0} dispositivo(s)…", "Mise à jour de {0} appareil(s)…", "{0} Gerät(e) werden aktualisiert…", "Aggiornamento di {0} dispositivo/i…", "Aktualizace {0} zařízení…", "{0} eszköz frissítése…", "デバイス {0} 台を更新中…", "기기 {0}대 업데이트 중…", "正在升級 {0} 台裝置…");
        Add("Updating 0%", "Actualizando 0%", "Mise à jour 0 %", "Update 0 %", "Aggiornamento 0%", "Aktualizace 0 %", "Frissítés 0%", "更新中 0%", "업데이트 0%", "升級 0%");
        Add("Updating {0}%", "Actualizando {0}%", "Mise à jour {0} %", "Update {0} %", "Aggiornamento {0}%", "Aktualizace {0} %", "Frissítés {0}%", "更新中 {0}%", "업데이트 {0}%", "升級 {0}%");
        Add("Complete ({0}%)", "Completado ({0}%)", "Terminé ({0} %)", "Abgeschlossen ({0} %)", "Completato ({0}%)", "Dokončeno ({0} %)", "Kész ({0}%)", "完了（{0}%）", "완료({0}%)", "處理完成（{0}%）");
        Add("Verified {0}, including {1} with warnings. Failed {2}.", "Verificados: {0}, incluidos {1} con avisos. Errores: {2}.", "Vérifiés : {0}, dont {1} avec avertissements. Échecs : {2}.", "Verifiziert: {0}, davon {1} mit Hinweisen. Fehlgeschlagen: {2}.", "Verificati: {0}, di cui {1} con avvisi. Non riusciti: {2}.", "Ověřeno: {0}, z toho {1} s upozorněním. Selhalo: {2}.", "Ellenőrizve: {0}, ebből figyelmeztetés: {1}. Sikertelen: {2}.", "検証済み {0} 台（うち警告あり {1} 台）、失敗 {2} 台。", "확인 완료 {0}대(경고 {1}대), 실패 {2}대.", "版本驗證通過 {0} 台（其中 {1} 台有提示），失敗 {2} 台。");
        Add("Queued", "En espera", "En attente", "Warteschlange", "In coda", "Ve frontě", "Várakozik", "待機中", "대기 중", "等待中");
        Add("✓ Updated and launched", "✓ Actualizado e iniciado", "✓ Mise à jour et lancement réussis", "✓ Aktualisiert und gestartet", "✓ Aggiornato e avviato", "✓ Aktualizováno a spuštěno", "✓ Frissítve és elindítva", "✓ 更新してアプリを起動しました", "✓ 업데이트 후 앱을 실행했습니다", "✓ 升級成功，已開啟 App");
        Add("Failed – insufficient device storage.", "Error: espacio de almacenamiento insuficiente en el dispositivo.", "Échec : espace de stockage insuffisant sur l’appareil.", "Fehler: Nicht genügend Gerätespeicher.", "Errore: spazio di archiviazione insufficiente sul dispositivo.", "Selhání: v zařízení není dostatek místa.", "Sikertelen: nincs elég tárhely az eszközön.", "失敗：デバイスの空き容量が不足しています。", "실패: 기기 저장 공간이 부족합니다.", "失敗：裝置可用安裝空間不足。");
        Add("Failed – ", "Error: ", "Échec : ", "Fehler: ", "Errore: ", "Selhalo: ", "Sikertelen: ", "失敗：", "실패: ", "失敗：");
        Add("Failed – {0}", "Error: {0}", "Échec : {0}", "Fehler: {0}", "Errore: {0}", "Selhalo: {0}", "Sikertelen: {0}", "失敗：{0}", "실패: {0}", "失敗：{0}");
        Add("{0} · {1}%", "{0} · {1}%", "{0} · {1} %", "{0} · {1} %", "{0} · {1}%", "{0} · {1} %", "{0} · {1}%", "{0} · {1}%", "{0} · {1}%", "{0} · {1}%");
        Add("1. Enable developer options", "1. Activar las opciones de desarrollador", "1. Activer les options pour les développeurs", "1. Entwickleroptionen aktivieren", "1. Attivare le opzioni sviluppatore", "1. Zapnout možnosti pro vývojáře", "1. Fejlesztői beállítások bekapcsolása", "1. 開発者向けオプションを有効にする", "1. 개발자 옵션 사용", "1. 開啟開發人員選項");
        Add("2. Enable wireless debugging", "2. Activar la depuración inalámbrica", "2. Activer le débogage sans fil", "2. WLAN-Debugging aktivieren", "2. Attivare il debug wireless", "2. Zapnout bezdrátové ladění", "2. Vezeték nélküli hibakeresés bekapcsolása", "2. ワイヤレス デバッグを有効にする", "2. 무선 디버깅 사용", "2. 開啟無線偵錯");
        Add("Open Settings → About tablet and find the blue-framed Version number or Build number row.", "Abre Ajustes → Información de la tablet y busca la fila Número de versión o Número de compilación marcada con un recuadro azul.", "Ouvrez Paramètres → À propos de la tablette et repérez la ligne Numéro de version ou Numéro de build encadrée en bleu.", "Öffne Einstellungen → Über das Tablet und suche die blau umrahmte Zeile Versionsnummer oder Buildnummer.", "Apri Impostazioni → Info sul tablet e individua la riga Numero versione o Numero build racchiusa nel riquadro blu.", "Otevřete Nastavení → Informace o tabletu a najděte modře orámovaný řádek Číslo verze nebo Číslo sestavení.", "Nyisd meg a Beállítások → A táblagépről részt, és keresd meg a kék kerettel jelölt Verziószám vagy Buildszám sort.", "設定 → タブレット情報を開き、青枠で示された「バージョン番号」または「ビルド番号」の行を探します。", "설정 → 태블릿 정보를 열고 파란색 테두리로 표시된 버전 번호 또는 빌드 번호 항목을 찾으세요.", "開啟「設定」→「關於平板電腦」，找到藍框標示的「版本號碼」或「組建號碼」項目。");
        Add("Open Settings → System → Developer options and find the blue-framed Wireless debugging switch.", "Abre Ajustes → Sistema → Opciones de desarrollador y busca el interruptor Depuración inalámbrica marcado con un recuadro azul.", "Ouvrez Paramètres → Système → Options pour les développeurs et repérez l’interrupteur Débogage sans fil encadré en bleu.", "Öffne Einstellungen → System → Entwickleroptionen und suche den blau umrahmten Schalter für WLAN-Debugging.", "Apri Impostazioni → Sistema → Opzioni sviluppatore e individua l’interruttore Debug wireless racchiuso nel riquadro blu.", "Otevřete Nastavení → Systém → Možnosti pro vývojáře a najděte modře orámovaný přepínač Bezdrátové ladění.", "Nyisd meg a Beállítások → Rendszer → Fejlesztői beállítások részt, és keresd meg a kék kerettel jelölt Vezeték nélküli hibakeresés kapcsolót.", "設定 → システム → 開発者向けオプションを開き、青枠で示された「ワイヤレス デバッグ」スイッチを探します。", "설정 → 시스템 → 개발자 옵션을 열고 파란색 테두리로 표시된 무선 디버깅 스위치를 찾으세요.", "開啟「設定」→「系統」→「開發人員選項」，找到藍框標示的「無線偵錯」開關。");
        Add("Tap the blue-framed Version number row 7 times.", "Toca 7 veces la fila Número de versión o Número de compilación enmarcada en azul.", "Appuyez 7 fois sur la ligne Numéro de version ou Numéro de build encadrée en bleu.", "Tippe siebenmal auf die blau umrahmte Zeile Versionsnummer oder Buildnummer.", "Tocca 7 volte la riga Numero versione o Numero build evidenziata nel riquadro blu.", "Sedmkrát klepněte na modře orámovaný řádek Číslo verze nebo Číslo sestavení.", "Koppints hétszer a kék kerettel jelölt Verziószám vagy Buildszám sorra.", "青枠で示された「バージョン番号」または「ビルド番号」を 7 回タップします。", "파란색 테두리로 표시된 버전 번호 또는 빌드 번호 항목을 7번 탭하세요.", "對藍框標示的「版本號碼」或「組建號碼」點按 7 次。");
        Add("If Wireless debugging is off, tap the blue-framed switch once to turn it on. Leave it alone if it is already on.", "Si Depuración inalámbrica está desactivada, pulsa una vez el interruptor enmarcado en azul para activarla. Si ya está activada, no lo pulses.", "Si le Débogage sans fil est désactivé, appuyez une fois sur l’interrupteur encadré en bleu pour l’activer. S’il est déjà activé, n’y touchez pas.", "Wenn WLAN-Debugging ausgeschaltet ist, tippe einmal auf den blau umrahmten Schalter, um es einzuschalten. Ist es bereits eingeschaltet, lass den Schalter unverändert.", "Se Debug wireless è disattivato, tocca una volta l’interruttore nel riquadro blu per attivarlo. Se è già attivo, non toccarlo.", "Pokud je Bezdrátové ladění vypnuté, zapněte jej jedním klepnutím na modře orámovaný přepínač. Pokud je již zapnuté, nepřepínejte jej.", "Ha a Vezeték nélküli hibakeresés ki van kapcsolva, koppints egyszer a kék kerettel jelölt kapcsolóra a bekapcsoláshoz. Ha már be van kapcsolva, hagyd úgy.", "ワイヤレス デバッグがオフの場合は、青枠のスイッチを 1 回タップしてオンにします。すでにオンなら、そのままにしてください。", "무선 디버깅이 꺼져 있으면 파란색 테두리로 표시된 스위치를 한 번 탭해 켜세요. 이미 켜져 있으면 그대로 두세요.", "若「無線偵錯」已關閉，請點按藍框中的開關 1 次將其開啟；若已開啟，請保持不變。");
        Add("Wireless debugging", "Depuración inalámbrica", "Débogage sans fil", "WLAN-Debugging", "Debug wireless", "Bezdrátové ladění", "Vezeték nélküli hibakeresés", "ワイヤレス デバッグ", "무선 디버깅", "無線偵錯");
        Add("Setup screenshot missing.", "Falta la captura de configuración.", "Capture d’écran de configuration manquante.", "Einrichtungs-Screenshot fehlt.", "Screenshot di configurazione mancante.", "Chybí snímek obrazovky nastavení.", "Hiányzik a beállítás képernyőképe.", "設定画面のスクリーンショットがありません。", "설정 스크린샷이 없습니다.", "缺少裝置設定畫面截圖。");
        Add("Menu labels in the screenshots are in English. Names may vary slightly by device or system language.", "Las capturas muestran los menús en inglés. Los nombres pueden variar según el dispositivo o el idioma del sistema.", "Les captures affichent les menus en anglais. Les noms peuvent varier selon l’appareil ou la langue du système.", "Die Screenshots zeigen englische Menüs. Die Bezeichnungen können je nach Gerät und Systemsprache leicht abweichen.", "Le schermate mostrano i menu in inglese. I nomi possono variare in base al dispositivo o alla lingua di sistema.", "Snímky obrazovky zobrazují nabídky v angličtině. Názvy se mohou mírně lišit podle zařízení a jazyka systému.", "A képernyőképeken a menük angolul láthatók. Az elnevezések eszközönként és rendszer nyelvenként eltérhetnek.", "スクリーンショットのメニューは英語表記です。デバイスやシステム言語によって名称が異なる場合があります。", "스크린샷의 메뉴는 영어로 표시됩니다. 기기나 시스템 언어에 따라 이름이 다를 수 있습니다.", "螢幕截圖中的選單為英文，不同裝置或系統語言的名稱可能略有不同。");
        Add("Could not start ADB.", "No se pudo iniciar ADB.", "Impossible de démarrer ADB.", "ADB konnte nicht gestartet werden.", "Impossibile avviare ADB.", "ADB se nepodařilo spustit.", "Az ADB nem indítható el.", "ADB を起動できませんでした。", "ADB를 시작할 수 없습니다.", "無法啟動 ADB。");
        Add("ADB timed out. Check the device connection.", "ADB agotó el tiempo de espera. Comprueba la conexión del dispositivo.", "Délai d’attente ADB dépassé. Vérifiez la connexion de l’appareil.", "ADB-Zeitüberschreitung. Prüfe die Geräteverbindung.", "Timeout ADB. Controlla la connessione del dispositivo.", "Časový limit ADB vypršel. Zkontrolujte připojení zařízení.", "Az ADB időtúllépést jelzett. Ellenőrizd az eszköz kapcsolatát.", "ADB がタイムアウトしました。デバイスの接続を確認してください。", "ADB 시간이 초과되었습니다. 기기 연결을 확인하세요.", "ADB 操作逾時，請檢查裝置連線。");
        Add("ADB command failed.", "Falló el comando ADB.", "Échec de la commande ADB.", "ADB-Befehl fehlgeschlagen.", "Comando ADB non riuscito.", "Příkaz ADB selhal.", "Az ADB-parancs nem sikerült.", "ADB コマンドに失敗しました。", "ADB 명령이 실패했습니다.", "ADB 指令失敗。");
        Add("ADB file transfer timed out. Check the device connection.", "La transferencia ADB agotó el tiempo de espera. Comprueba la conexión del dispositivo.", "Délai de transfert ADB dépassé. Vérifiez la connexion de l’appareil.", "Zeitüberschreitung bei ADB-Dateiübertragung. Prüfe die Geräteverbindung.", "Timeout trasferimento ADB. Controlla la connessione del dispositivo.", "Přenos souboru ADB vypršel. Zkontrolujte připojení zařízení.", "Az ADB-fájlátvitel időtúllépést jelzett. Ellenőrizd az eszköz kapcsolatát.", "ADB ファイル転送がタイムアウトしました。デバイスの接続を確認してください。", "ADB 파일 전송 시간이 초과되었습니다. 기기 연결을 확인하세요.", "ADB 檔案傳輸逾時，請檢查裝置連線。");
        Add("ADB file transfer failed.", "Falló la transferencia de archivos ADB.", "Échec du transfert de fichier ADB.", "ADB-Dateiübertragung fehlgeschlagen.", "Trasferimento file ADB non riuscito.", "Přenos souboru ADB selhal.", "Az ADB-fájlátvitel nem sikerült.", "ADB ファイル転送に失敗しました。", "ADB 파일 전송에 실패했습니다.", "ADB 檔案傳輸失敗。");
        Add("Enter the six-digit pairing code.", "Introduce el código de emparejamiento de seis dígitos.", "Saisissez le code d’association à six chiffres.", "Gib den sechsstelligen Kopplungscode ein.", "Inserisci il codice di associazione a sei cifre.", "Zadejte šestimístný párovací kód.", "Add meg a hatjegyű párosítási kódot.", "6 桁のペア設定コードを入力してください。", "6자리 페어링 코드를 입력하세요.", "請輸入六位數配對碼。");
        Add("Pairing failed. Check the pairing port and code.", "Falló el emparejamiento. Comprueba el puerto y el código de emparejamiento.", "Échec de l’association. Vérifiez le port et le code d’association.", "Kopplung fehlgeschlagen. Prüfe Kopplungsport und -code.", "Associazione non riuscita. Controlla la porta e il codice di associazione.", "Párování selhalo. Zkontrolujte párovací port a kód.", "A párosítás nem sikerült. Ellenőrizd a párosítási portot és kódot.", "ペア設定に失敗しました。ペア設定用ポートとコードを確認してください。", "페어링에 실패했습니다. 페어링 포트와 코드를 확인하세요.", "配對失敗，請檢查配對連接埠與配對碼。");
        Add("Cannot read the installed LinkHub App version.", "No se puede leer la versión instalada de LinkHub App.", "Impossible de lire la version de LinkHub App installée.", "Die installierte LinkHub-App-Version kann nicht gelesen werden.", "Impossibile leggere la versione installata di LinkHub App.", "Nelze přečíst nainstalovanou verzi aplikace LinkHub.", "Nem olvasható a telepített LinkHub App verziója.", "インストール済みの LinkHub App のバージョンを読み取れません。", "설치된 LinkHub App 버전을 읽을 수 없습니다.", "無法讀取裝置上 LinkHub App 的版本。");
        Add("Serial unavailable. Checking model and app version only.", "Número de serie no disponible. Solo se comprobarán el modelo y la versión de la aplicación.", "Numéro de série indisponible. Vérification du modèle et de la version de l’application uniquement.", "Seriennummer nicht verfügbar. Es werden nur Modell und App-Version geprüft.", "Numero di serie non disponibile. Verifica solo del modello e della versione dell’app.", "Sériové číslo není dostupné. Kontroluje se pouze model a verze aplikace.", "A sorozatszám nem érhető el. Csak a modellt és az alkalmazás verzióját ellenőrizzük.", "シリアル番号を取得できません。モデルとアプリのバージョンのみ確認します。", "일련번호를 확인할 수 없습니다. 모델과 앱 버전만 확인합니다.", "無法確認序號，僅檢查型號與應用程式版本。");
        Add("Device identity changed. Rescan before updating.", "La identidad del dispositivo ha cambiado. Vuelve a buscar antes de actualizar.", "L’identité de l’appareil a changé. Relancez la recherche avant la mise à jour.", "Geräteidentität geändert. Suche vor dem Update erneut.", "L’identità del dispositivo è cambiata. Ripeti la scansione prima di aggiornare.", "Identita zařízení se změnila. Před aktualizací znovu vyhledejte zařízení.", "Megváltozott az eszközazonosság. Frissítés előtt keress újra.", "デバイスの識別情報が変わりました。更新前に再スキャンしてください。", "기기 식별 정보가 변경되었습니다. 업데이트 전에 다시 검색하세요.", "裝置身分已變更，請重新掃描後再升級。");
        Add("The installed version is equal to or newer than the APK. Rescan before updating.", "La versión instalada es igual o más reciente que el APK. Vuelve a buscar antes de actualizar.", "La version installée est identique ou plus récente que l’APK. Relancez la recherche avant la mise à jour.", "Die installierte Version ist gleich oder neuer als die APK. Suche vor dem Update erneut.", "La versione installata è uguale o più recente dell’APK. Ripeti la scansione prima di aggiornare.", "Nainstalovaná verze je stejná nebo novější než APK. Před aktualizací znovu vyhledejte zařízení.", "A telepített verzió megegyezik az APK-val vagy újabb annál. Frissítés előtt keress újra.", "インストール済みのバージョンは APK と同じか、それより新しいです。更新前に再スキャンしてください。", "설치된 버전이 APK와 같거나 더 최신입니다. 업데이트 전에 다시 검색하세요.", "裝置版本已等於或高於 APK，請重新掃描後再升級。");
        Add("Sending APK with ADB file sync", "Enviando APK mediante sincronización de archivos ADB", "Envoi de l’APK par synchronisation de fichiers ADB", "APK wird per ADB-Dateisynchronisierung übertragen", "Invio dell’APK tramite sincronizzazione file ADB", "Odesílání APK pomocí synchronizace souborů ADB", "APK küldése ADB-fájlszinkronizálással", "ADB ファイル同期で APK を転送中", "ADB 파일 동기화로 APK 전송 중", "正在透過 ADB 檔案同步傳送 APK");
        Add("Writing APK to the Android install session", "Escribiendo el APK en la sesión de instalación de Android", "Écriture de l’APK dans la session d’installation Android", "APK wird in die Android-Installationssitzung geschrieben", "Scrittura dell’APK nella sessione di installazione Android", "Zápis APK do instalační relace Androidu", "APK írása az Android telepítési munkamenetbe", "Android のインストール セッションに APK を書き込み中", "Android 설치 세션에 APK 기록 중", "正在寫入 Android 安裝工作階段");
        Add("Installing on Android", "Instalando en Android", "Installation sur Android", "Installation unter Android", "Installazione su Android", "Instalace v systému Android", "Telepítés Androidon", "Android にインストール中", "Android에 설치 중", "Android 正在安裝");
        Add("ADB transfer ended early. The device did not receive the complete APK, so installation did not finish. Check the device network and debugging connection, then retry. Original error: ", "La transferencia ADB terminó antes de tiempo. El dispositivo no recibió el APK completo y la instalación no finalizó. Comprueba la red y la conexión de depuración y vuelve a intentarlo. Error original: ", "Le transfert ADB s’est interrompu trop tôt. L’appareil n’a pas reçu l’APK complet et l’installation a échoué. Vérifiez le réseau et la connexion de débogage, puis réessayez. Erreur d’origine : ", "Die ADB-Übertragung wurde vorzeitig beendet. Das Gerät hat nicht die vollständige APK erhalten; die Installation wurde nicht abgeschlossen. Prüfe Netzwerk und Debugging-Verbindung und versuche es erneut. Ursprünglicher Fehler: ", "Il trasferimento ADB si è interrotto prima del termine. Il dispositivo non ha ricevuto l’APK completo e l’installazione non è finita. Controlla rete e debug, poi riprova. Errore originale: ", "Přenos ADB skončil předčasně. Zařízení neobdrželo celý soubor APK, takže instalace nebyla dokončena. Zkontrolujte síť a ladicí připojení a zkuste to znovu. Původní chyba: ", "Az ADB-átvitel idő előtt megszakadt. Az eszköz nem kapta meg a teljes APK-t, ezért a telepítés nem fejeződött be. Ellenőrizd a hálózatot és a hibakeresési kapcsolatot, majd próbáld újra. Eredeti hiba: ", "ADB 転送が途中で終了しました。APK 全体がデバイスに届かなかったため、インストールは完了していません。ネットワークとデバッグ接続を確認して再試行してください。元のエラー：", "ADB 전송이 일찍 종료되었습니다. 기기에 APK 전체가 전송되지 않아 설치가 완료되지 않았습니다. 네트워크와 디버깅 연결을 확인한 뒤 다시 시도하세요. 원래 오류: ", "ADB 傳輸提前中斷：裝置未收到完整 APK，因此安裝尚未完成。請檢查裝置網路與偵錯連線後重試。原始錯誤：");
        Add("Verifying version and launching", "Verificando la versión e iniciando la aplicación", "Vérification de la version et lancement", "Version wird geprüft und App gestartet", "Verifica della versione e avvio", "Ověřování verze a spouštění", "Verzió ellenőrzése és indítás", "バージョンを確認して起動中", "버전 확인 및 실행 중", "正在驗證版本並啟動");
        Add("Installed version {0}, expected {1}.", "Versión instalada: {0}; se esperaba {1}.", "Version installée : {0}, version attendue : {1}.", "Installierte Version {0}, erwartet wurde {1}.", "Versione installata {0}, prevista {1}.", "Nainstalovaná verze {0}, očekávána {1}.", "Telepített verzió: {0}, elvárt: {1}.", "インストール後のバージョンは {0} です（想定 {1}）。", "설치된 버전은 {0}입니다. 예상 버전: {1}.", "安裝後版本為 {0}，預期為 {1}。");
        Add("Verified, but the app launcher was not found.", "Versión verificada, pero no se encontró el iniciador de la aplicación.", "Version vérifiée, mais le lanceur de l’application est introuvable.", "Version geprüft, aber App-Launcher nicht gefunden.", "Versione verificata, ma launcher dell’app non trovato.", "Verze ověřena, ale spouštěč aplikace nebyl nalezen.", "A verzió ellenőrizve, de az alkalmazásindító nem található.", "バージョンは確認できましたが、アプリの起動項目が見つかりません。", "버전은 확인했지만 앱 실행 항목을 찾을 수 없습니다.", "版本已驗證，但找不到 App 啟動入口。");
        Add("Verified, but the device did not confirm launch.", "Versión verificada, pero el dispositivo no confirmó el inicio.", "Version vérifiée, mais l’appareil n’a pas confirmé le lancement.", "Version geprüft, aber das Gerät hat den Start nicht bestätigt.", "Versione verificata, ma il dispositivo non ha confermato l’avvio.", "Verze ověřena, ale zařízení nepotvrdilo spuštění.", "A verzió ellenőrizve, de az eszköz nem erősítette meg az indítást.", "バージョンは確認できましたが、デバイスから起動確認を取得できませんでした。", "버전은 확인했지만 기기에서 실행을 확인하지 못했습니다.", "版本已驗證，但裝置未確認 App 已啟動。");
        Add("Verified, but the app failed to launch.", "Versión verificada, pero no se pudo iniciar la aplicación.", "Version vérifiée, mais l’application n’a pas pu démarrer.", "Version geprüft, aber die App konnte nicht gestartet werden.", "Versione verificata, ma l’app non si è avviata.", "Verze ověřena, ale aplikaci se nepodařilo spustit.", "A verzió ellenőrizve, de az alkalmazás nem indult el.", "バージョンは確認できましたが、アプリを起動できませんでした。", "버전은 확인했지만 앱을 실행하지 못했습니다.", "版本已驗證，但 App 啟動失敗。");
        Add("Configuring and verifying port 5555", "Configurando y comprobando el puerto 5555", "Configuration et vérification du port 5555", "Port 5555 wird eingerichtet und geprüft", "Configurazione e verifica della porta 5555", "Konfigurace a ověřování portu 5555", "5555-ös port beállítása és ellenőrzése", "ポート 5555 を設定して確認中", "포트 5555 설정 및 확인 중", "正在設定並驗證連接埠 5555");
        Add("Cannot verify port 5555.", "No se puede comprobar el puerto 5555.", "Impossible de vérifier le port 5555.", "Port 5555 kann nicht geprüft werden.", "Impossibile verificare la porta 5555.", "Port 5555 nelze ověřit.", "Az 5555-ös port nem ellenőrizhető.", "ポート 5555 を確認できません。", "포트 5555를 확인할 수 없습니다.", "無法驗證連接埠 5555。");
        Add("Updated, but port 5555 could not be verified.", "Actualizado, pero no se pudo comprobar el puerto 5555.", "Mise à jour effectuée, mais le port 5555 n’a pas pu être vérifié.", "Aktualisiert, aber Port 5555 konnte nicht geprüft werden.", "Aggiornato, ma non è stato possibile verificare la porta 5555.", "Aktualizováno, ale port 5555 nelze ověřit.", "Frissítve, de az 5555-ös port nem ellenőrizhető.", "更新しましたが、ポート 5555 を確認できませんでした。", "업데이트했지만 포트 5555를 확인할 수 없습니다.", "已升級，但無法驗證連接埠 5555。");
        Add("The server returned an unverifiable cache response.", "El servidor devolvió una respuesta de caché que no se puede verificar.", "Le serveur a renvoyé une réponse de cache invérifiable.", "Der Server lieferte eine nicht überprüfbare Cache-Antwort.", "Il server ha restituito una risposta cache non verificabile.", "Server vrátil neověřitelnou odpověď mezipaměti.", "A szerver nem ellenőrizhető gyorsítótár-választ adott.", "サーバーから検証できないキャッシュ応答が返されました。", "서버가 확인할 수 없는 캐시 응답을 반환했습니다.", "伺服器回應了無法驗證的快取內容。");
        Add("latest.apk is unavailable (HTTP 404). Try later.", "latest.apk no está disponible (HTTP 404). Inténtalo más tarde.", "latest.apk est indisponible (HTTP 404). Réessayez plus tard.", "latest.apk ist nicht verfügbar (HTTP 404). Versuche es später erneut.", "latest.apk non è disponibile (HTTP 404). Riprova più tardi.", "latest.apk není dostupný (HTTP 404). Zkuste to později.", "A latest.apk nem érhető el (HTTP 404). Próbáld újra később.", "latest.apk を取得できません（HTTP 404）。しばらくしてから再試行してください。", "latest.apk를 사용할 수 없습니다(HTTP 404). 나중에 다시 시도하세요.", "目前無法取得 latest.apk（HTTP 404），請稍後重試。");
        Add("The server file kept changing while negotiating the download. Try again.", "El archivo del servidor siguió cambiando al negociar la descarga. Vuelve a intentarlo.", "Le fichier serveur a continué de changer pendant la négociation du téléchargement. Réessayez.", "Die Serverdatei änderte sich während der Download-Aushandlung ständig. Versuche es erneut.", "Il file sul server continuava a cambiare durante la negoziazione del download. Riprova.", "Soubor na serveru se během přípravy stahování měnil. Zkuste to znovu.", "A szerverfájl folyamatosan változott a letöltés előkészítése közben. Próbáld újra.", "ダウンロード方式の調整中にサーバー上のファイルが変化しました。再試行してください。", "다운로드 방식을 협상하는 동안 서버 파일이 계속 변경되었습니다. 다시 시도하세요.", "協商下載方式時伺服器檔案持續變動，請重試。");
        Add("Incomplete download (HTTP {0}).", "Descarga incompleta (HTTP {0}).", "Téléchargement incomplet (HTTP {0}).", "Download unvollständig (HTTP {0}).", "Download incompleto (HTTP {0}).", "Neúplné stažení (HTTP {0}).", "A letöltés nem teljes (HTTP {0}).", "ダウンロードが不完全です（HTTP {0}）。", "다운로드가 완료되지 않았습니다(HTTP {0}).", "下載回應不完整（HTTP {0}）。");
        Add("Downloaded file length does not match the expected size.", "El tamaño del archivo descargado no coincide con el esperado.", "La taille du fichier téléchargé ne correspond pas à la taille attendue.", "Die Größe der heruntergeladenen Datei stimmt nicht mit der erwarteten Größe überein.", "La dimensione del file scaricato non corrisponde a quella prevista.", "Velikost staženého souboru neodpovídá očekávané velikosti.", "A letöltött fájl mérete nem egyezik a várttal.", "ダウンロードしたファイルのサイズが想定と一致しません。", "다운로드한 파일 크기가 예상과 다릅니다.", "下載檔案長度與預期不符。");
        Add("The update file has an invalid size.", "El archivo de actualización tiene un tamaño no válido.", "La taille du fichier de mise à jour est invalide.", "Die Update-Datei hat eine ungültige Größe.", "Il file di aggiornamento ha una dimensione non valida.", "Soubor aktualizace má neplatnou velikost.", "A frissítőfájl mérete érvénytelen.", "更新ファイルのサイズが無効です。", "업데이트 파일 크기가 올바르지 않습니다.", "升級檔大小無效。");
        Add("The update file is too large to segment safely.", "El archivo de actualización es demasiado grande para dividirlo de forma segura.", "Le fichier de mise à jour est trop volumineux pour être segmenté en toute sécurité.", "Die Update-Datei ist zu groß, um sie sicher aufzuteilen.", "Il file di aggiornamento è troppo grande per essere suddiviso in sicurezza.", "Soubor aktualizace je příliš velký na bezpečné rozdělení.", "A frissítőfájl túl nagy a biztonságos szegmentáláshoz.", "更新ファイルが大きすぎるため、安全に分割できません。", "업데이트 파일이 너무 커서 안전하게 분할할 수 없습니다.", "升級檔過大，無法安全分段下載。");
        Add("The server representation changed during the download.", "La representación del archivo del servidor cambió durante la descarga.", "La représentation du fichier serveur a changé pendant le téléchargement.", "Die Serverdarstellung der Datei hat sich während des Downloads geändert.", "La rappresentazione del file sul server è cambiata durante il download.", "Reprezentace souboru na serveru se během stahování změnila.", "A szerverfájl reprezentációja megváltozott a letöltés közben.", "ダウンロード中にサーバー上のファイル情報が変化しました。", "다운로드 중 서버 파일 표현이 변경되었습니다.", "下載期間伺服器檔案表示已變更。");
        Add("The server did not return the requested entity range.", "El servidor no devolvió el rango de datos solicitado.", "Le serveur n’a pas renvoyé la plage de données demandée.", "Der Server hat den angeforderten Datenbereich nicht zurückgegeben.", "Il server non ha restituito l’intervallo di dati richiesto.", "Server nevrátil požadovaný rozsah dat.", "A szerver nem a kért adattartományt küldte vissza.", "要求したデータ範囲がサーバーから返されませんでした。", "요청한 데이터 범위를 서버가 반환하지 않았습니다.", "伺服器未傳回要求的資料範圍。");
        Add("The server returned a mismatched Content-Range.", "El servidor devolvió un Content-Range que no coincide.", "Le serveur a renvoyé un Content-Range incohérent.", "Der Server lieferte einen nicht passenden Content-Range zurück.", "Il server ha restituito un Content-Range non corrispondente.", "Server vrátil neodpovídající Content-Range.", "A szerver nem egyező Content-Range fejlécet küldött.", "サーバーから不一致の Content-Range が返されました。", "서버가 일치하지 않는 Content-Range를 반환했습니다.", "伺服器傳回的 Content-Range 不相符。");
        Add("The server returned an unexpected range length.", "El servidor devolvió una longitud de rango inesperada.", "Le serveur a renvoyé une longueur de plage inattendue.", "Der Server lieferte eine unerwartete Bereichslänge zurück.", "Il server ha restituito una lunghezza dell’intervallo imprevista.", "Server vrátil neočekávanou délku rozsahu.", "A szerver váratlan tartományhosszt küldött.", "サーバーから想定外の範囲サイズが返されました。", "서버가 예상하지 못한 범위 길이를 반환했습니다.", "伺服器傳回非預期的範圍長度。");
        Add("The server sent more bytes than requested.", "El servidor envió más bytes de los solicitados.", "Le serveur a envoyé plus d’octets que demandé.", "Der Server hat mehr Bytes als angefordert gesendet.", "Il server ha inviato più byte del richiesto.", "Server odeslal více bajtů, než bylo požadováno.", "A szerver a kértnél több bájtot küldött.", "サーバーから要求した量を超えるデータが送信されました。", "서버가 요청한 것보다 더 많은 바이트를 보냈습니다.", "伺服器傳送的位元組數超出要求。");
        Add("The downloaded segment ended early.", "El segmento descargado terminó antes de tiempo.", "Le segment téléchargé s’est terminé prématurément.", "Das heruntergeladene Segment endete vorzeitig.", "Il segmento scaricato è terminato in anticipo.", "Stažený segment skončil předčasně.", "A letöltött szegmens idő előtt véget ért.", "ダウンロードした分割データが途中で終了しました。", "다운로드한 구간이 조기에 끝났습니다.", "下載區段提前結束。");
        Add("The APK has changed. Reload it before updating.", "El APK ha cambiado. Vuelve a cargarlo antes de actualizar.", "L’APK a changé. Rechargez-le avant la mise à jour.", "Die APK wurde geändert. Lade sie vor dem Update erneut.", "L’APK è cambiato. Ricaricalo prima di aggiornare.", "Soubor APK se změnil. Před aktualizací jej znovu načtěte.", "Az APK megváltozott. Frissítés előtt töltsd be újra.", "APK が変更されています。更新前に再読み込みしてください。", "APK가 변경되었습니다. 업데이트 전에 다시 불러오세요.", "APK 已變更，請重新載入後再升級。");
        Add("Missing or invalid AndroidManifest.xml.", "Falta AndroidManifest.xml o no es válido.", "AndroidManifest.xml est manquant ou invalide.", "AndroidManifest.xml fehlt oder ist ungültig.", "AndroidManifest.xml mancante o non valido.", "AndroidManifest.xml chybí nebo je neplatný.", "Az AndroidManifest.xml hiányzik vagy érvénytelen.", "AndroidManifest.xml がないか、形式が無効です。", "AndroidManifest.xml이 없거나 올바르지 않습니다.", "AndroidManifest.xml 遺失或格式無效。");
        Add("Invalid APK string pool.", "Grupo de cadenas del APK no válido.", "Pool de chaînes APK invalide.", "Ungültiger APK-Stringpool.", "Pool di stringhe APK non valido.", "Neplatný fond řetězců APK.", "Érvénytelen APK-sztringkészlet.", "APK の文字列プールが無効です。", "APK 문자열 풀이 올바르지 않습니다.", "APK 字串集區無效。");
        Add("Invalid APK string length.", "Longitud de cadena APK no válida.", "Longueur de chaîne APK invalide.", "Ungültige APK-Zeichenfolgenlänge.", "Lunghezza stringa APK non valida.", "Neplatná délka řetězce APK.", "Érvénytelen APK-sztringhossz.", "APK の文字列長が無効です。", "APK 문자열 길이가 올바르지 않습니다.", "APK 字串長度無效。");
        Add("Invalid APK manifest format.", "Formato del manifiesto APK no válido.", "Format du manifeste APK invalide.", "Ungültiges APK-Manifestformat.", "Formato del manifest APK non valido.", "Neplatný formát manifestu APK.", "Érvénytelen APK-jegyzékformátum.", "APK マニフェストの形式が無効です。", "APK 매니페스트 형식이 올바르지 않습니다.", "APK 資訊清單格式無效。");
        Add("Invalid APK manifest structure.", "Estructura del manifiesto APK no válida.", "Structure du manifeste APK invalide.", "Ungültige APK-Manifeststruktur.", "Struttura del manifest APK non valida.", "Neplatná struktura manifestu APK.", "Érvénytelen APK-jegyzékszerkezet.", "APK マニフェストの構造が無効です。", "APK 매니페스트 구조가 올바르지 않습니다.", "APK 資訊清單結構無效。");
        Add("Invalid APK string pool structure.", "Estructura del grupo de cadenas APK no válida.", "Structure du pool de chaînes APK invalide.", "Ungültige APK-Stringpoolstruktur.", "Struttura del pool di stringhe APK non valida.", "Neplatná struktura fondu řetězců APK.", "Érvénytelen APK-sztringkészlet-szerkezet.", "APK 文字列プールの構造が無効です。", "APK 문자열 풀 구조가 올바르지 않습니다.", "APK 字串集區結構無效。");
        Add("Invalid APK manifest attributes.", "Atributos del manifiesto APK no válidos.", "Attributs du manifeste APK invalides.", "Ungültige APK-Manifestattribute.", "Attributi del manifest APK non validi.", "Neplatné atributy manifestu APK.", "Érvénytelen APK-jegyzékattribútumok.", "APK マニフェスト属性が無効です。", "APK 매니페스트 속성이 올바르지 않습니다.", "APK 資訊清單屬性無效。");
        Add("The APK package name does not match LinkHub App.", "El nombre del paquete APK no coincide con LinkHub App.", "Le nom du package APK ne correspond pas à LinkHub App.", "Der APK-Paketname stimmt nicht mit LinkHub App überein.", "Il nome del pacchetto APK non corrisponde a LinkHub App.", "Název balíčku APK neodpovídá aplikaci LinkHub.", "Az APK csomagneve nem egyezik a LinkHub App alkalmazással.", "APK のパッケージ名が LinkHub App と一致しません。", "APK 패키지 이름이 LinkHub App과 일치하지 않습니다.", "APK 套件名稱與 LinkHub App 不符。");
        Add("Cannot read the APK versionCode.", "No se puede leer versionCode del APK.", "Impossible de lire versionCode dans l’APK.", "versionCode der APK kann nicht gelesen werden.", "Impossibile leggere versionCode dall’APK.", "Z APK nelze přečíst versionCode.", "Nem olvasható az APK versionCode értéke.", "APK の versionCode を読み取れません。", "APK versionCode를 읽을 수 없습니다.", "無法讀取 APK 的 versionCode。");
        Add("Both range bounds are required.", "Se requieren los dos límites del rango.", "Les deux bornes de la plage sont requises.", "Beide Bereichsgrenzen sind erforderlich.", "Sono richiesti entrambi i limiti dell’intervallo.", "Jsou vyžadovány obě meze rozsahu.", "A tartomány mindkét határa szükséges.", "範囲の開始値と終了値の両方が必要です。", "범위의 시작과 끝 값이 모두 필요합니다.", "範圍的起點與終點皆為必要欄位。");
        return result;
    }
}
