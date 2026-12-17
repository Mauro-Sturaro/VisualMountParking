using System.Collections.Generic;
using System.Drawing;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.IO;
using System;
using System.Drawing.Imaging;

namespace VisualMountParking
{

    public class Config
    {
        #region AutoPark settings
        public AutoParkSetting AutoParkAR { get; set; }
        public AutoParkSetting AutoParkDec { get; set; }

        #endregion


        #region Image settings

        [JsonIgnore] // We save the image as a distinct file
        public Bitmap ReferenceImage1 { get; set; }
        [JsonIgnore] // We save the image as a distinct file
        public Bitmap ReferenceImage2 { get; set; }
        // Impostazioni della camera attiva (CameraName): è il valore che usano AutoPark e Preview
        public string CameraSettings { get; set; }
        public string CameraName { get; set; }
        // Ultime impostazioni inserite per ciascun tipo di camera, così cambiando tipo nei
        // Settings non si perde l'URL/percorso degli altri
        public Dictionary<string, string> CameraSettingsByType { get; set; }
        public bool? AutosizeImage { get; set; }

        #endregion

        #region UI settings

        // null = no saved preference yet -> follow the OS theme
        public bool? DarkTheme { get; set; }

        #endregion

        #region Action settings

        public CommandUri LightOnCommand { get; set; }
        public CommandUri LightOffCommand { get; set; }

        #endregion

        #region Telescope setting
        public string TelescopeDriver { get; set; }

        // Velocità dei movimenti MoveAxis (°/s), usate dai pulsanti e dall'AutoPark
        public double SlowRate { get; set; }
        public double FastRate { get; set; }
        // Comando facoltativo inviato con CommandBlind prima di ogni movimento alla velocità
        // corrispondente, per le montature che con MoveAxis usano solo il verso e prendono la
        // velocità da un preset interno (vuoto = nessun comando)
        public string SlowCommand { get; set; }
        public string FastCommand { get; set; }
        public bool SpeedCommandRaw { get; set; }

        // Durata dei movimenti delle frecce doppie (secondi)
        public double ManualMoveSeconds { get; set; }

        // Velocità usata dall'AutoPark e durata della sua prima mossa per asse (secondi)
        public MoveSpeed AutoParkSpeed { get; set; }
        public double AutoParkRaSeconds { get; set; }
        public double AutoParkDecSeconds { get; set; }

        // Impostazioni delle versioni precedenti, lette solo per la migrazione e poi azzerate
        // (con il valore di default non vengono più scritte nel file)
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
        public double MoveRaRate { get; set; }
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
        public double MoveDecRate { get; set; }
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
        public double MoveRaTime { get; set; }
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
        public double MoveDecTime { get; set; }
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
        public double FastTimeMultiplier { get; set; }
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
        public double FastRateMultiplier { get; set; }
        public double PositionTolerance { get; set; }
        // Tentativi di riconoscimento dei marker per ogni misura dell'AutoPark (con poca luce
        // o fuoco imperfetto il riconoscimento può fallire su singoli fotogrammi)
        public int MarkerRecognitionAttempts { get; set; }

        // Attesa dopo ogni movimento di AutoPark prima di acquisire l'immagine (secondi)
        public double SettleSeconds { get; set; }
        // Tempo massimo complessivo di movimento per una procedura AutoPark (secondi);
        // 0 = automatico (5 volte la somma delle durate della prima mossa RA e Dec)
        public double MaxAutoParkMoveSeconds { get; set; }
        #endregion

        #region Park check settings
        // Sito (gradi decimali, longitudine positiva a Est): riferimento indipendente dalla
        // montatura per verificare che ora, sito e coordinate che riporta siano coerenti.
        // null = non configurato, verifica disattivata.
        public double? SiteLatitude { get; set; }
        public double? SiteLongitude { get; set; }
        // Posizione fisica di park (gradi). null = non configurata.
        public double? ParkAltitude { get; set; }
        public double? ParkAzimuth { get; set; }
        // Scarto massimo (gradi) tra Alt/Az riportati e posizione di park
        public double ParkPositionTolerance { get; set; }
        // Scarto massimo (gradi) tra RA/Dec riportati e quelli calcolati da Alt/Az, sito e ora del PC
        public double CoordinatesTolerance { get; set; }
        #endregion

        #region Private Methods
        private static string GetConfigPath()
        {
            string appName = "VisualMountParking";
            var appdata = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), appName);
            if (!Directory.Exists(appdata))
                Directory.CreateDirectory(appdata);
            return appdata;
        }
        private static string GetConfigFilename()
        {
            var appdata = GetConfigPath();
            var configFilename = Path.Combine(appdata, "Config.json");
            return configFilename;
        }
        private static string GetImageFilename(int n)
        {
            var appdata = GetConfigPath();
            var configFilename = Path.Combine(appdata, $"ReferenceImage{n}.png");
            return configFilename;
        }
        #endregion

        #region Public Methods
        public void Save()
        {
            var filename = GetConfigFilename();
            string jsonString = JsonSerializer.Serialize(this);
            File.WriteAllText(filename, jsonString);
            if (ReferenceImage1 != null)
                ReferenceImage1.Save(GetImageFilename(1));
            if (ReferenceImage2 != null)
                ReferenceImage2.Save(GetImageFilename(2));
        }

        private static Bitmap LoadImage(int n)
        {
            var imageFileName = GetImageFilename(n);
            if (File.Exists(imageFileName))
            {
                using (var img = Image.FromFile(imageFileName))
                {
                    return new Bitmap(img);
                }
            }
            else
                return null;
        }

        // Converte le impostazioni dei file di configurazione delle versioni precedenti
        // (velocità RA/Dec, tempi, moltiplicatori ">>") nelle velocità Slow/Fast, in modo che
        // pulsanti e AutoPark si muovano come con quelle impostazioni: i pulsanti singoli
        // usavano velocità e tempo RA/Dec, quelli doppi li moltiplicavano, l'AutoPark usava
        // la velocità singola e il tempo doppio.
        private static void MigrateSpeedSettings(Config cfg)
        {
            var oldRate = cfg.MoveRaRate != 0 ? Math.Abs(cfg.MoveRaRate) : 1;
            var rateMultiplier = cfg.FastRateMultiplier >= 1 ? cfg.FastRateMultiplier : 2;
            var timeMultiplier = cfg.FastTimeMultiplier >= 1 ? cfg.FastTimeMultiplier : 3;
            var oldRaTime = (cfg.MoveRaTime > 0 ? cfg.MoveRaTime : 1) * timeMultiplier;
            var oldDecTime = (cfg.MoveDecTime > 0 ? cfg.MoveDecTime : 1) * timeMultiplier;

            if (cfg.SlowRate <= 0)
                cfg.SlowRate = oldRate;
            if (cfg.FastRate <= 0)
                cfg.FastRate = cfg.SlowRate * rateMultiplier;
            if (cfg.ManualMoveSeconds <= 0)
                cfg.ManualMoveSeconds = oldRaTime;
            if (cfg.AutoParkRaSeconds <= 0)
                cfg.AutoParkRaSeconds = oldRaTime;
            if (cfg.AutoParkDecSeconds <= 0)
                cfg.AutoParkDecSeconds = oldDecTime;

            cfg.MoveRaRate = cfg.MoveDecRate = cfg.MoveRaTime = cfg.MoveDecTime = 0;
            cfg.FastRateMultiplier = cfg.FastTimeMultiplier = 0;
        }

        /// <summary>Rate (°/s) and optional mount command of the given speed.</summary>
        public double GetRate(MoveSpeed speed) => speed == MoveSpeed.Fast ? FastRate : SlowRate;
        public string GetSpeedCommand(MoveSpeed speed) => speed == MoveSpeed.Fast ? FastCommand : SlowCommand;

        /// <summary>Last settings entered for the given camera type ("" if none).</summary>
        public string GetCameraSettingsFor(string cameraName)
        {
            if (cameraName != null && CameraSettingsByType != null
                && CameraSettingsByType.TryGetValue(cameraName, out var value))
                return value ?? "";
            return "";
        }

        public void SetCameraSettingsFor(string cameraName, string settings)
        {
            if (cameraName == null)
                return;
            if (CameraSettingsByType == null)
                CameraSettingsByType = new Dictionary<string, string>();
            CameraSettingsByType[cameraName] = settings ?? "";
        }

        public static Config Load()
        {
            var filename = GetConfigFilename();
            Config cfg;
            if (File.Exists(filename))
            {
                string jsonString = File.ReadAllText(filename);
                cfg = JsonSerializer.Deserialize<Config>(jsonString);
                cfg.ReferenceImage1 = LoadImage(1);
                cfg.ReferenceImage2 = LoadImage(2);
            }
            else
            {
                cfg = new Config();
                cfg.PositionTolerance = 3;
            }

            MigrateSpeedSettings(cfg);
            if (cfg.SettleSeconds <= 0)
                cfg.SettleSeconds = 0.5;
            if (cfg.MarkerRecognitionAttempts < 1)
                cfg.MarkerRecognitionAttempts = 5;
            if (cfg.MaxAutoParkMoveSeconds < 0)
                cfg.MaxAutoParkMoveSeconds = 0;
            if (cfg.ParkPositionTolerance <= 0)
                cfg.ParkPositionTolerance = 1.0;
            if (cfg.CoordinatesTolerance <= 0)
                cfg.CoordinatesTolerance = 0.5;
            // Config delle versioni precedenti: c'era solo l'impostazione della camera attiva
            if (cfg.CameraSettingsByType is null)
                cfg.CameraSettingsByType = new Dictionary<string, string>();
            if (!string.IsNullOrEmpty(cfg.CameraName) && !cfg.CameraSettingsByType.ContainsKey(cfg.CameraName))
                cfg.CameraSettingsByType[cfg.CameraName] = cfg.CameraSettings ?? "";
            if (cfg.AutoParkAR is null)
                cfg.AutoParkAR = new AutoParkSetting();
            if (cfg.AutoParkDec is null)
                cfg.AutoParkDec = new AutoParkSetting();
            return cfg;
        }

        public Config Clone()
        {
            string jsonString = JsonSerializer.Serialize(this);
            var newcfg = JsonSerializer.Deserialize<Config>(jsonString);
            if (ReferenceImage1 != null)
                newcfg.ReferenceImage1 = new Bitmap(ReferenceImage1);
            if (ReferenceImage2 != null)
                newcfg.ReferenceImage2 = new Bitmap(ReferenceImage2);
            return newcfg;
        }
        #endregion
    }

}
