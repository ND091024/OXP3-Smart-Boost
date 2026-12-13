<p align="center">
  <img src="assets/smart-boost-banner.jpeg" width="100%" alt="OXP3 Smart Boost">
</p>

[한국어](README.md) · [English](README.en.md) · [日本語](README.ja.md) · [简体中文](README.zh-CN.md) · [Español](README.es.md) · [Português (BR)](README.pt-BR.md) · [Deutsch](README.de.md) · **Français**

> **Mise à jour de la documentation · 2026-12-13**  
> La présentation et le guide de démarrage sont disponibles en huit langues. L’interface et les fichiers à télécharger restent inchangés.

# OXP3 Smart Boost

Active le boost CPU pour les jeux enregistrés. À la fermeture du dernier jeu, l’application désactive le boost et restaure les limites de fréquence modifiées.

**Windows 11 x64 · .NET Framework 4.8**  
**ONEXPLAYER 3 uniquement**, même si le X2 Mini utilise le même G3E. Les réglages de Windows et OneXConsole peuvent augmenter la température et la consommation ou rendre le système instable.

> [!WARNING]
> **Vous assumez la responsabilité de l’installation et de l’utilisation du logiciel.** Cet outil est indépendant. Sauvegardez vos données et vos réglages avant de commencer.

**[Télécharger · v0.6.3 ZIP](https://github.com/ND091024/OXP3-Smart-Boost/raw/refs/heads/main/downloads/OXP3-Smart-Boost-v0.6.3.zip)** · [Guide complet · 한국어](README.txt)

## Premiers pas

1. Avant la mise à jour, fermez les jeux, attendez OFF et quittez l’ancienne version. Décompressez le ZIP et lancez `OXP3Boost.exe`.
2. Ajoutez le fichier EXE du jeu. Smart est sélectionné par défaut. Full retire les limites supplémentaires pour le jeu choisi.
3. Activez les capteurs HWiNFO et Shared Memory Support. Vérifiez CPU Package dans `코어 클럭 · 진단`.

## Fonctionnement

Smart limite les cœurs P / E + LP E à 3 000 / 2 000 MHz. Dès 78 °C, les plafonds passent à 2 800 / 1 800 MHz. Ils reviennent aux valeurs initiales à 75 °C ou moins. Les limites existantes plus basses restent prioritaires.

Sans capteur, Smart démarre avec les plafonds par défaut. Si le signal disparaît, les derniers plafonds restent actifs. Fermer la fenêtre maintient la surveillance. Après un plantage, relancez le logiciel et vérifiez la restauration avant de supprimer les réglages.

[TESTS](source/TESTS.txt) · [BUILD](source/build.cmd)
