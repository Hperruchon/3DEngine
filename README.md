# 3DEngine

[Français](#français) · [English](#english)

![La fenêtre avec une pièce choisie et ses cotes, les cinq espaces en haut et les outils en bas](docs/images/window.png)

## Français

3DEngine est un outil de dessin 3D pour concevoir, vérifier et fabriquer de vrais objets, avec l'aide d'un agent. C'est un
projet open source, en cours de travail. La fenêtre est en français ou en anglais.

**À lire en premier**

- [Ce que l'app sait faire](docs/fr/ce-que-l-app-sait-faire.md), et ce qu'elle ne sait pas encore faire
- [Où on en est](docs/fr/ou-on-en-est.md), et la suite
- [La charte](docs/fr/charte.md) : le but du projet et ses dix promesses

**Lancer l'app sur un PC**

Il faut le [SDK .NET 10](https://dotnet.microsoft.com/download/dotnet/10.0), version 10.0.300 ou plus, et une carte graphique
avec Vulkan 1.3. Dans le dossier du projet :

```powershell
dotnet run --project Client.Desktop/Client.Desktop.csproj
```

L'app s'ouvre sur une feuille où tu traces tout de suite. Elle propose aussi deux exemples et l'ouverture d'un fichier. Les autres options sont dans
[le guide de lancement](Client.Desktop/Documentation/Running.md), en anglais.

**Lancer l'app sur un téléphone Android**

Il faut Android 13 ou plus. Aucun paquet n'est publié : on construit l'app, puis on l'installe avec un câble. Les étapes sont
dans [la feuille d'essai du téléphone](docs/android-test-sheet.md), en anglais.

## English

3DEngine is a 3D design tool to design, check and make real objects, with the help of an agent. It is an open-source
project, and work on it continues.

**Run the app on a computer**

You need the [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0), version 10.0.300 or later, and a graphics card
with Vulkan 1.3. In the folder of the project:

```powershell
dotnet run --project Client.Desktop/Client.Desktop.csproj
```

The app opens on a sheet where you draw at once. It also offers two examples and the opening of a file. [The guide to run the
app](Client.Desktop/Documentation/Running.md) gives the other options.

**Run the app on an Android phone**

You need Android 13 or later. No package is published. [The test sheet of the phone](docs/android-test-sheet.md) gives the
steps to build and install the app.

**Read more**

- [The charter](docs/CHARTER.md): the purpose and the ten promises
- [The map of the repository](docs/INDEX.md)
- [The guide for an agent](docs/guides/agent-loop.md)
- [The rules of the work](CLAUDE.md)

## Licence

[MIT](LICENSE). The licences of the parts of other projects are in [THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md).
