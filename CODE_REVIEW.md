# Code Review — VisualMountParking

Prima revisione: luglio 2026 (patch c2000cb, follow-up 06007df)
Ultimo aggiornamento dello stato: 17 dicembre 2026 (master fa16133)
Ambito: codice C# (.NET Framework 4.8, WinForms, ASCOM, Emgu.CV/ArUco)

## Panoramica

Il progetto ha una separazione chiara tra:
- la sorgente immagine (`Camera/`, con l'interfaccia `ICamera` e una factory);
- il riconoscimento dei marker (`Markers/`, ArUco via Emgu.CV);
- la logica di parcheggio automatico (`AutoPark.cs`) e la verifica del park (`ParkCheck.cs`);
- la UI (`MainForm`/`SettingsForm`).

Non ci sono problemi architetturali gravi.

## Stato in sintesi

| # | Punto | Stato |
|---|-------|-------|
| 1.1 | Formula di convergenza dell'AutoPark | Risolto (f35a80c) |
| 1.2 | `PositionTolerance` decimal/double | Risolto (06007df) |
| 1.3 | `ImageRectangle` letto via reflection | Risolto (branch `code-review-followup`) |
| 2.1 | `Mat` non rilasciati in `ArucoDetector` | Risolto (c2000cb) |
| 2.2 | `HttpClient` creato a ogni chiamata | Risolto (c2000cb) |
| 3.1 | Eccezioni non registrate, nessun log persistente | Risolto (c13444e, branch `code-review-followup`) |
| 3.2 | `AsyncUtil.RunSync` blocca la UI | Risolto (branch `code-review-followup`) |
| 4 | Codice morto e namespace | Risolto (c2000cb, 06007df) |
| 4 | `MainForm.cs` troppo grande | Risolto (branch `code-review-followup`) |
| 5 | Validazione TLS disattivata per tutto il processo | Risolto (06007df): l'eccezione vale solo per la camera |

---

## 1. Bug e correttezza

### 1.1 Formula di convergenza dell'AutoPark — RISOLTO
La vecchia `MinimizeDistance` usava `Cx = -q / (2·m)` per trovare il punto più vicino
all'origine sulla retta per A e B. La formula era sbagliata e divideva per zero quando non
c'era spostamento sull'asse x.

Il metodo è stato eliminato (f35a80c). `SlewOneAxis` ora calcola la frazione del movimento con
la proiezione `f = -(B·d)/|d|²`, che vale per qualsiasi orientamento della traiettoria.

Sono stati aggiunti anche:
- limiti di sicurezza: numero massimo di mosse per asse, tempo massimo, controllo di
  divergenza e di stallo (`AutoParkException`);
- un'attesa di assestamento dopo ogni mossa;
- nuovi tentativi quando i marker non vengono riconosciuti (`MarkerRecognitionAttempts`).

### 1.2 `PositionTolerance` decimal/double — RISOLTO
Ora è `double` in `Config`; la conversione in `decimal` avviene solo per i `NumericUpDown`
in `SettingsForm`.

### 1.3 `ImageRectangle` letto via reflection — RISOLTO
`MainForm.GetStretch` leggeva la proprietà `internal` `PictureBox.ImageRectangle` via
reflection per sapere dove viene disegnata l'immagine in modalità `Zoom`, e quindi dipendeva
da un'API interna del framework.

Ora il rettangolo viene calcolato da `MainForm.GetZoomImageRectangle`: l'immagine è scalata
per stare tutta nel controllo, mantenendo le proporzioni, e centrata. Il calcolo usa gli
stessi arrotondamenti di WinForms; il confronto con la proprietà interna su 2800
combinazioni di dimensioni di immagine e controllo non ha mostrato differenze.

---

## 2. Gestione risorse (memory leak)

### 2.1 `Mat` non rilasciati in `ArucoDetector` — RISOLTO
`image24.ToMat()` e le righe di `rvecs`/`tvecs` sono avvolti in `using`. Senza `using`, la
memoria non gestita di OpenCV si perdeva a ogni analisi, e l'app resta accesa tutta la notte.

### 2.2 `HttpClient` creato a ogni chiamata — RISOLTO
`WebUtils` e `UrlCamera` usano ciascuno un `HttpClient` statico condiviso. `UrlCamera` usa un
timeout di 10 s (il default è 100 s) e disattiva la cache.

---

## 3. Robustezza e gestione degli errori

### 3.1 Eccezioni non registrate — RISOLTO
Oggi ci sono:
- `AppLog`, un log persistente su file con pulizia dei file vecchi;
- un gestore globale delle eccezioni;
- il log dell'AutoPark visibile anche in `LogForm`;
- per `RtspCamera`, connessioni, errori e riconnessioni scritti in `AppLog`.

Sul branch `code-review-followup` sono passati in `AppLog` anche i catch che scrivevano solo in
`Debug.WriteLine`:
- camera URL e file: immagine non caricata, risposta HTTP non riuscita;
- `AutoPark.ConnectCamera`: camera non inizializzata (passaggio a `DummyCamera`);
- montatura: errori del driver nelle letture in polling (`Connected`, stato, singole
  proprietà di posizione e sito), comandi di stop falliti, tracking non disattivato,
  secondo `AbortSlew` dopo lo stop, inizio e fine del park;
- comandi della luce: esito, errore HTTP o eccezione (prima non veniva controllato nemmeno
  il codice di risposta);
- chiusura dell'app: stop o disconnessione della montatura falliti.

Per le operazioni in polling (immagine ogni 250 ms, stato della montatura ogni 500 ms) la
classe `LogOnChange` scrive un errore solo quando compare o cambia, e poi una riga
"di nuovo OK" quando l'operazione torna a funzionare. Così il log resta leggibile anche
con la camera spenta per tutta la notte o con un driver che non implementa una proprietà.

Restano fuori `Console.WriteLine` in `ArucoDetector.Detect3DPositions`, codice non usato, e
i `catch { }` attorno a `StopAnyMovement` nei percorsi di errore, che registra già da sé
ogni comando fallito.

### 3.2 `AsyncUtil.RunSync` blocca la UI — RISOLTO
`RunSync` bloccava il thread dell'interfaccia in due punti:
- `SettingsForm.btPreview_Click`, l'anteprima della camera: fino a ~20 s con RTSP;
- `EditCommand.btTest_Click`, il test del comando URL: fino a 100 s se il dispositivo non
  risponde.

Ora i due handler sono `async void` e usano `await`. Durante l'attesa il pulsante è
disabilitato e c'è il cursore di attesa; se la finestra viene chiusa nel frattempo, il
risultato viene scartato. L'anteprima gira con `Task.Run`, perché alcune camere fanno lavoro
sincrono prima del primo `await`. `AsyncUtil.cs` non era più usato ed è stato rimosso.

---

## 4. Qualità del codice e manutenibilità

- **Codice morto** — risolto: `ImageDecorator.cs` e lo `using` inutilizzato in
  `DummyCamera.cs` sono stati rimossi.
- **Namespace** — risolto: i file in `Markers/` dichiarano `VisualMountParking.Markers`.
- **`MainForm.cs`** — risolto. Era arrivato a ~900 righe. Ora è diviso in:
  - `OverlayRenderer.cs`: disegno dell'overlay dei marker (`Draw`, `DrawMarker`,
    `DrawStringWithBackground`) e calcolo dell'area dell'immagine; classe statica senza stato;
  - `MainForm.MountControl.cs`: connessione, park, frecce a pressione e a durata con il
    watchdog, STOP e stato dei pulsanti;
  - `MainForm.Position.cs`: riquadro con le coordinate della montatura e loro verifica;
  - `MainForm.cs` (~400 righe): avvio, tema, immagine, Settings, AutoPark e log.

  Il controllo della montatura è una parte della stessa classe (`partial`) e non una classe a
  sé: usa direttamente molti controlli della finestra, e separarlo avrebbe richiesto di
  passarglieli tutti senza un vero guadagno. Il codice è stato solo spostato, senza
  cambiare il comportamento.
- **Commenti misti italiano/inglese** — restano alcuni casi (`//ToDo evitare la copia` in
  `MainForm`, `// per sicurezza`). Ha senso uniformarli solo se il progetto viene condiviso.

---

## 5. Sicurezza

### Validazione TLS — RISOLTO
Prima il bypass della validazione del certificato valeva per tutto il processo, tramite
`ServicePointManager.ServerCertificateValidationCallback` in `Program.cs`. Ora è impostato
solo sugli `HttpClientHandler` di `UrlCamera` e `WebUtils`: sono le connessioni verso la
camera e i dispositivi in rete locale, che usano certificati self-signed.

Se in futuro l'app parlerà con servizi su internet, va usato un `HttpClient` separato con la
validazione normale.

---

## Prossimi passi suggeriti

Tutti i punti della revisione sono chiusi. Restano solo i commenti misti italiano/inglese
(4), da uniformare se il progetto verrà condiviso.
