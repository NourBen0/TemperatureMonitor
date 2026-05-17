# Temperature Monitor – IHM Temps Réel

Interface de visualisation de capteurs de température en C# .NET 8 WinForms.

## Arborescence du projet

```
TemperatureMonitor/
├── TemperatureMonitor.csproj     ← Fichier projet .NET 8 WinForms
├── Program.cs                     ← Point d'entrée
├── MainForm.cs                    ← UI principale + événements
├── MainForm.Designer.cs           ← Fichier designer (minimal)
├── SerialService.cs               ← Communication port série
├── SimulatorService.cs            ← Simulateur de sonde intégré
├── DataModel.cs                   ← TempData + AppConfig
├── ChartRenderer.cs               ← Graphique temps réel
├── AlertManager.cs                ← Seuils et alarmes
├── ConfigService.cs               ← Lecture/écriture config.json
├── config.json                    ← Configuration par défaut
├── GIT_COMMANDS.md                ← Guide Git complet
└── README.md                      ← Ce fichier
```

---

## Prérequis

- **Visual Studio Community 2022** (ou 2022 Preview)
- SDK **.NET 8.0** installé (inclus dans VS 2022)
- Workload **« Développement .NET Desktop »** installé dans VS

---

## Étapes pour ouvrir et compiler

### Option A – Via Visual Studio

1. Ouvrir **Visual Studio 2022**
2. `Fichier → Ouvrir → Projet/Solution`
3. Sélectionner `TemperatureMonitor.csproj`
4. Attendre que NuGet restaure `System.IO.Ports`
5. Appuyer sur **F5** (Démarrer)

### Option B – Via ligne de commande (dotnet CLI)

```bash
cd TemperatureMonitor
dotnet restore
dotnet build
dotnet run
```

---

## Tester SANS matériel réel (Simulateur intégré)

Le simulateur est 100 % logiciel, **aucun port COM ni câble n'est requis**.

1. Lancer l'application
2. Cliquer **« ▶ Démarrer la simulation »**
3. La courbe commence immédiatement à défiler avec des données réalistes
4. Des pics de température sont générés aléatoirement pour tester les alarmes

> Le simulateur génère des données toutes les **500 ms** avec une dérive progressive
> et des pics aléatoires qui dépassent les seuils.

---

## Tester avec un vrai port série

Pour simuler un périphérique matériel :

1. Installer **com0com** (ports COM virtuels) ou utiliser un module USB-UART
2. Sélectionner le port dans la liste déroulante
3. Cliquer **« Connecter »**
4. Envoyer des trames au format : `TEMP:23.5\n` à 9600 bauds

---

## Fonctionnalités

| Fonctionnalité | Description |
|----------------|-------------|
| 🔌 Port série | Sélection COM, ouverture/fermeture, lecture async |
| 🔬 Simulateur | Données réalistes sans matériel |
| 📈 Graphique | Courbe 30s défilante, mise à jour 2×/s |
| ⏸ Pause | Gel de l'affichage sans perdre les données |
| ⚠ Alarmes | Clignotement + bip si dépassement de seuil |
| 💾 Export CSV | Sauvegarde horodatée de toutes les mesures |
| ⚙ Config JSON | Paramètres persistants entre les sessions |

---

## Format des données série

```
TEMP:23.5\n
TEMP:-2.1\n
TEMP:100.0\n
```

- Préfixe obligatoire : `TEMP:`
- Valeur : nombre décimal (point comme séparateur)
- Terminaison : `\n` (LF)
- Les lignes invalides sont **ignorées** et loguées (pas de crash)

---

## Configuration (config.json)

```json
{
  "PortName": "COM3",
  "BaudRate": 9600,
  "ThresholdLow": 10.0,
  "ThresholdHigh": 35.0,
  "BeepEnabled": true
}
```

La config est **chargée au démarrage** et **sauvegardée à la fermeture**.
