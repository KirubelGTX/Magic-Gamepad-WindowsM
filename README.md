# Magic Gamepad Server 🎮

The Windows companion app for [Magic Gamepad](https://github.com/Technosaurus8/Magic-Gamepad-Android) — turns your Android phone into a wireless game controller for your PC.

---

## What is Magic Gamepad Server?

Magic Gamepad Server runs on your Windows PC and communicates with the Magic Gamepad Android app over Bluetooth, Wi-Fi, or USB. It receives input from your phone and translates it into gamepad, keyboard, or mouse input on your PC.

> **Note:** This app requires the [Magic Gamepad Android app](https://play.google.com/store/apps/details?id=com.technosaurus.MagicGamepad) installed on your Android phone.

---

## Download

Download the latest installer from the [official website]([#](https://technosaurus8.github.io/MagicGamepad/))

The installer bundles everything you need including the required ViGEmBus driver.

---

## Requirements

- Windows 10 or higher (Windows 7/8 not tested)
- .NET Framework 4.7.2
- [Magic Gamepad](https://play.google.com/store/apps/details?id=com.technosaurus.MagicGamepad) installed on your Android phone

---

## Installation

1. Download the installer from the [official website](https://technosaurus8.github.io/MagicGamepad/)
2. Run the installer and follow the on-screen instructions
3. ViGEmBus driver will be installed automatically
4. Launch **Magic Gamepad Server** from the Start Menu
5. Open the Magic Gamepad app on your Android phone and connect

---

## Building from Source

1. Clone the repository:
   ```bash
   git clone https://github.com/Technosaurus8/Magic-Gamepad-Windows.git
   ```
2. Open the solution in **Visual Studio**
3. Restore NuGet packages
4. Build the solution

> **Note:** You will need to install [ViGEmBus](https://github.com/ViGEm/ViGEmBus) manually when running from source since it is only bundled in the installer.

> **Note:** You will need to provide your own `.pfx` certificate for builds.

---

## Dependencies

| Library | License |
|---|---|
| [32feet.NET](https://github.com/inthehand/32feet) | MIT |
| [ViGEmBus](https://github.com/ViGEm/ViGEmBus) | BSD 3-Clause |
| [InputSimulator](https://github.com/michaelnoonan/inputsimulator) | MIT |
| [AutoUpdater.NET](https://github.com/ravibpatel/AutoUpdater.NET) | MIT |

---

## License

This project is licensed under the [MIT License](LICENSE).
