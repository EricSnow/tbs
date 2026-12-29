# Setting up TBS in VS Code, step by step

This guide takes you from an ordinary Windows PC to running TBS from its code, changing something, and seeing your change in the game. You don't need to have programmed before. Allow about an hour, most of it waiting for downloads.

Everything here is free. If you already know your way around .NET and Git, [`INSTALL.md`](INSTALL.md) is the short version.

*Checked in December 2026. VS Code gets a new version almost every week, so a button may have moved or have a slightly different name.*

**On this page**
* [Before you start](#before-you-start)
* [Step 1: Install VS Code](#step-1-install-vs-code)
* [Step 2: Install the .NET 11 SDK](#step-2-install-the-net-11-sdk)
* [Step 3: Install Git](#step-3-install-git)
* [Step 4: Add C# to VS Code](#step-4-add-c-to-vs-code)
* [Step 5: Get the code](#step-5-get-the-code)
* [Step 6: Prepare the project (once)](#step-6-prepare-the-project-once)
* [Step 7: Run the game](#step-7-run-the-game)
* [Your first change](#your-first-change)
* [Look inside the running game](#look-inside-the-running-game)
* [Run the tests](#run-the-tests)
* [Get the latest version later](#get-the-latest-version-later)
* [Share your change](#share-your-change)
* [Other ways to do it](#other-ways-to-do-it)
* [When something goes wrong](#when-something-goes-wrong)
* [Words you will meet](#words-you-will-meet)

## Before you start
**Your computer needs:**
* **Windows 11** is best. It may also work on 64-bit Windows 10, but .NET 11 officially supports only a few editions of that. TBS doesn't run on a Mac, Linux or a Chromebook, but you can still [read the code there](#read-the-code-without-installing-anything).
* **Direct3D 12 graphics.** To check, press <kbd>Windows</kbd>+<kbd>R</kbd>, type `dxdiag` and press <kbd>Enter</kbd>. On the **Display** tab, look for a number starting with `12_` next to **Feature Levels**. Without one, the game may not start.
* A few GB of free space, and permission to install programs.

**If you're under 18, or it isn't your computer,** ask a parent, a teacher or the owner first. Installing programs can need an administrator's password.

**Staying safe:**
* Download only from the links on this page. Search results and adverts sometimes lead to fake download pages.
* You don't need an account to get the code, run the game or change it. You need a GitHub account only to [share a change](#share-your-change). GitHub accounts are for people [aged 13 or over](https://docs.github.com/en/site-policy/github-terms/github-terms-of-service), and some countries ask for more.
* What you post on GitHub is public. Leave out your full name, school, address, phone number and passwords.
* VS Code may offer you AI features and ask you to sign in for them. TBS doesn't need them, so you can close those messages.

## Step 1: Install VS Code
VS Code (Visual Studio Code) is the program you will read, change and run the code in. It isn't the same as *Visual Studio*, a bigger program from Microsoft with a purple icon.

1. Go to <https://code.visualstudio.com/Download>.
2. Click the big **Windows** button. It gives you the **User Installer**, which doesn't need an administrator.
3. Open the file you downloaded. Keep the choices it suggests, and make sure **Add to PATH** is ticked.
4. Open VS Code.

**Check it worked:** VS Code opens and shows a **Welcome** page.

VS Code tells you when there is a new version. Say yes, and it updates itself.

## Step 2: Install the .NET 11 SDK
.NET turns the code into a program Windows can run. *SDK* means the version for people who make programs.

1. Go to <https://dotnet.microsoft.com/download/dotnet/11.0>.
2. In the **SDK** box at the top (not **Runtime**), find **Windows** under **Installers** and click **x64**. Only pick **Arm64** if your PC has a Snapdragon processor.
3. Open the file you downloaded, click **Install**, and wait until it says it is finished.

## Step 3: Install Git
Git downloads the code and remembers every change made to it. VS Code uses it behind the scenes.

1. Go to <https://git-scm.com/install/windows> and download the **x64** setup (**ARM64** for a Snapdragon PC).
2. Open the file. It asks a lot of questions: keep every answer it suggests and click **Next** until it installs. If it lets you choose Git's default editor, you can pick **Visual Studio Code**.

**Check steps 2 and 3 worked:**
1. Close VS Code and open it again, so it notices the new programs.
2. In the menu at the top, choose **Terminal > New Terminal**. A box opens at the bottom where you can type commands.
3. Type `dotnet --version` and press <kbd>Enter</kbd>. You should see a number starting with `11.`
4. Type `git --version` and press <kbd>Enter</kbd>. You should see `git version` and a number.

If you see *"is not recognized"* instead, look at [When something goes wrong](#when-something-goes-wrong).

## Step 4: Add C# to VS Code
TBS is written in a language called C# (say "see sharp"). An *extension* teaches VS Code to understand it.

1. Click the **Extensions** button on the left edge of VS Code (four squares), or press <kbd>Ctrl</kbd>+<kbd>Shift</kbd>+<kbd>X</kbd>.
2. Type `C# Dev Kit` in the search box.
3. Choose **C# Dev Kit** by **Microsoft** and click **Install**. It brings the other extensions it needs with it.

It may ask you to sign in with a Microsoft account. It works if you don't, but its licence may expect you to have one. It is free for learning, for personal projects and for open-source projects like this one. If you can't or don't want to have an account, use [only the C# extension](#without-the-c-dev-kit) instead.

## Step 5: Get the code
Downloading a project with Git is called *cloning* it.

*Do you already know you want to send a change to the project? Then make a [fork](#share-your-change) first, and use your fork's address in point 3.*

1. In VS Code, press <kbd>Ctrl</kbd>+<kbd>Shift</kbd>+<kbd>P</kbd>. This opens the **Command Palette**, a search box for everything VS Code can do.
2. Type `Git: Clone` and press <kbd>Enter</kbd>. (With no folder open, the **Clone Repository** button in the **Source Control** view on the left does the same.)
3. Paste this address and press <kbd>Enter</kbd>:
   ```
   https://github.com/EricSnow/tbs.git
   ```
4. Choose where to put it. A simple folder such as `C:\Code` is best. Avoid folders that OneDrive copies to the internet, which often includes **Documents** and **Desktop**: it can lock files while you build. VS Code makes a `tbs` folder inside the one you choose.
5. When VS Code asks whether to open the cloned repository, click **Open**.
6. When it asks **Do you trust the authors of the files in this folder?**, choose **Yes**. Without that it won't build or run anything. Only say yes to projects you have a reason to trust.

**Check it worked:** the **Explorer** on the left (<kbd>Ctrl</kbd>+<kbd>Shift</kbd>+<kbd>E</kbd>) shows folders called `AI`, `Core`, `Tests` and `UI`.

Next time, choose **File > Open Recent** to come back to it.

## Step 6: Prepare the project (once)
The game's fonts are built with a small extra tool, which this command downloads.

1. Choose **Terminal > New Terminal**. The line should end with `tbs>`, the project's folder.
2. Type this and press <kbd>Enter</kbd>:
   ```
   dotnet tool restore
   ```

**Check it worked:** after some lines about tools, it says `Restore was successful.`

## Step 7: Run the game
1. In the **Explorer** on the left, find the **Solution Explorer** section, near the bottom, and open it. It lists four projects: `TBS.AI`, `TBS.Core`, `TBS.Tests` and `TBS.UI`. The first time, it can take a minute to appear.
2. Right-click **TBS.UI**, the game itself, and choose **Debug > Start New Instance**.
3. Wait. The first time takes a few minutes, because it downloads the libraries TBS uses and builds everything. After that it is much faster.

**The game opens in its own window. You did it!**

To stop, choose **Exit** in the game's main menu, or press <kbd>Shift</kbd>+<kbd>F5</kbd> in VS Code.

**A faster way next time:** open any file from the `UI` folder that ends in `.cs`, and press <kbd>F5</kbd>. If VS Code asks what to run, choose **C#**, then **TBS.UI**.

## Your first change
Let's make Infantry nearly free.

1. If the game is running, close it.
2. In VS Code, press <kbd>Ctrl</kbd>+<kbd>P</kbd>, type `Units.json` and choose the one in `UI/Content`. This file describes every unit in the game.
3. Press <kbd>Ctrl</kbd>+<kbd>F</kbd> and search for `"Infantry": {`. Just below it is this line:
   ```
   "price": 1500,
   ```
4. Change `1500` to `100`. Keep the comma. Press <kbd>Ctrl</kbd>+<kbd>S</kbd> to save.
5. Run the game as in [step 7](#step-7-run-the-game). Choose **Play Game** and pick the map **1C2 - Gunfighter!**. Choose **Start**, then **Start** again on the **Players** screen. Click one of your two factories, near the bottom left of the map: Infantry now costs 100.

**To undo it:** click the **Source Control** button on the left edge (three dots joined by lines). It lists every file you changed. Click a file to compare it with the original, or point at it and click the curved arrow (**Discard Changes**) to put the original back.

This is why Git is so useful: as long as you can discard your changes, you can't break anything for good. So try things! Other good places to play:
* `UI/Content/Units.json`: how far units move, what they cost, what they can carry. The top of the file explains each word.
* `UI/Content/DamageChart.json`: how much damage each unit does to each other one.
* The game's own **Map Editor**, for maps of your own, with no code at all.
* [`SKINS.md`](SKINS.md): how to replace the game's pictures with yours.
* [`AI_SETTINGS.md`](AI_SETTINGS.md): how the computer player decides what to buy.

## Look inside the running game
A *breakpoint* pauses the game at a line of code, so you can see what it is doing. It is the best way to find out how something works.

1. Press <kbd>Ctrl</kbd>+<kbd>P</kbd>, type `FogOption.cs` and press <kbd>Enter</kbd>.
2. Find the line `public void Switch() => IsOn = !IsOn;`. Click just to the left of its line number. A red dot appears.
3. Run the game, choose **Play Game**, then click **Fog of war: Off**.
4. The game freezes and VS Code shows the line in yellow. In the **Run and Debug** view on the left, open `this` under **Variables** to see that `IsOn` is `false`.
5. Press <kbd>F10</kbd> to run that line, or <kbd>F5</kbd> to let the game go on. Click the red dot to remove it.

The game isn't broken while it is paused: it is waiting for you. If you can't see VS Code, press <kbd>Alt</kbd>+<kbd>Tab</kbd>.

## Run the tests
TBS has about 2,000 small programs, called *tests*, which check that the rules still work. Run them after changing code.

The quickest way is in the terminal (**Terminal > New Terminal**):
```
dotnet test --project Tests/TBS.Tests.csproj
```
At the end it says how many tests passed and failed. If you made Infantry cost 100, some tests fail, and they are right to: they check what the computer does with the real prices.

**With buttons instead:**
1. Press <kbd>Ctrl</kbd>+<kbd>,</kbd> (comma) to open the settings. Stay on the **User** tab and search for `testing platform protocol`. If **Dotnet > Test Window: Use Testing Platform Protocol** is there, tick it. TBS uses a newer kind of test that needs it.
2. Press <kbd>Ctrl</kbd>+<kbd>Shift</kbd>+<kbd>P</kbd>, type `Developer: Reload Window` and press <kbd>Enter</kbd>.
3. Click the **Testing** button on the left (a flask). If the list is empty, click **Refresh Tests** at the top of it and wait for the build.
4. Click the play button next to a test, or next to all of them. A green tick means it passed. A red cross means it failed: click it to see why.

## Get the latest version later
1. Close the game.
2. Open the **Source Control** view, click the **...** at its top, and choose **Pull**.

If it says your changes would be overwritten, discard them first, or [put them on a branch](#share-your-change) and commit them.

If the game no longer builds afterwards, run `dotnet tool restore` again. A new version may need a newer tool.

## Share your change
Once you have made something you are proud of, you can offer it to the project. Beginners are welcome. Look through the [issues](https://github.com/EricSnow/tbs/issues) for ideas, and please read the [code of conduct](CODE_OF_CONDUCT.md) first.

You can't change the project directly. You change your own online copy, called a *fork*, and then ask for your change to be added, which is called a *pull request*.

**Once:**
1. Make an account at <https://github.com/signup>. The username is public, so don't use your real name unless you want to.
2. In GitHub's settings, open **Emails**, tick **Keep my email addresses private**, and copy the address ending in `@users.noreply.github.com` that it shows you.
3. Tell Git who you are. Your name and address are saved in every change you share, where everyone can see them, so use your username and that private address. In VS Code's terminal:
   ```
   git config --global user.name "your-username"
   git config --global user.email "the-address-you-copied"
   ```
4. Go to <https://github.com/EricSnow/tbs> and click **Fork**, then **Create fork**.
5. Follow [step 5](#step-5-get-the-code) again with your fork's address, `https://github.com/your-username/tbs.git`. Use a different folder if you already have a copy, then do [step 6](#step-6-prepare-the-project-once) there.

**For each change:**
1. **Make a branch,** a separate line of work: click the branch name (`master`) at the bottom left of VS Code, choose **Create new branch...**, and give it a short name such as `faster-tanks`.
2. **Make your change,** then run the game and the tests.
3. **Commit it,** which saves a step in Git's history. In the **Source Control** view, point at each file you want to include and click **+**. Write a short message saying what you changed, and click **Commit**.
4. **Click Publish Branch.** The first time, VS Code asks you to sign in to GitHub in your browser. If it asks where to publish, choose your fork.
5. **Ask for it to be added.** Open <https://github.com/EricSnow/tbs> and click **Compare & pull request** in the yellow box above the files. Check that the *base repository* is `EricSnow/tbs` and the *base* is `master`. Say what you changed and why, then click **Create pull request**.

GitHub then builds your change and runs the tests. For your first pull request, somebody from the project may have to allow that, so don't worry if it waits. A person then reads your change, and may ask you to improve it. That is normal and happens to everybody. To change something, commit again and click **Sync Changes**: the pull request updates itself.

[`AGENTS.md`](AGENTS.md) has the project's rules for code. The ones to know first: C# files are indented with tabs, a change to the game's rules needs a test, and one pull request does one thing.

## Other ways to do it
### Install everything with commands
If you like the terminal, open **PowerShell** from the Start menu and run these one at a time. They replace steps 1 to 4:
```
winget install Microsoft.VisualStudioCode
winget install Microsoft.DotNet.SDK.11
winget install --id Git.Git -e --source winget
```
Close PowerShell and open it again, then:
```
code --install-extension ms-dotnettools.csdevkit
```

### Without the C# Dev Kit
In [step 4](#step-4-add-c-to-vs-code), install the extension called just **C#** (also by Microsoft) instead. It needs no Microsoft account. You still get colours, suggestions and error messages, but no **Solution Explorer** and no list of tests. Run the game from the terminal:
```
dotnet run --project UI/TBS.UI.csproj
```

### Without Git
On the [project's page](https://github.com/EricSnow/tbs), click **Code > Download ZIP**. Right-click the file you get, choose **Extract All...**, then use **File > Open Folder** in VS Code to open the folder that has `TBS.sln` in it, and go on from step 6 (the terminal's line then ends with `tbs-master>`). You can run and change the game, but you can't undo with **Discard Changes**, get new versions or share your work.

### Read the code without installing anything
Open the [project's page](https://github.com/EricSnow/tbs) in a browser while signed in to GitHub, and press the <kbd>.</kbd> (full stop) key. A small version of VS Code opens in the browser, on any computer. It can't run the game.

### Visual Studio
Visual Studio Community is a bigger program than VS Code, also free for learning and open source, with everything for C# built in. It needs a version that supports .NET 11. Open `TBS.sln`, right-click **TBS.UI**, choose **Set as Startup Project** and press <kbd>F5</kbd>.

## When something goes wrong
Everyone gets errors, all the time. Read the *first* error in the list: the others often come from it. Copying its text into a search engine, without anything personal in it, usually helps.

| What you see | What to do |
|---|---|
| `dotnet` or `git` *is not recognized* | Close VS Code completely and open it again. If that doesn't help, restart the PC, then install it again (steps 2 and 3). |
| *No .NET SDKs were found*, or *does not support targeting .NET 11.0* | You have the **Runtime** or an older SDK. Install the **.NET 11 SDK** (step 2) and restart VS Code. |
| An error about `dotnet-mgcb`, or *Run "dotnet tool restore"* | Do [step 6](#step-6-prepare-the-project-once) again. Check that the terminal's line ends with `tbs>`. |
| *The project file could not be found*, or *Couldn't find a project to run* | The terminal is in another folder. Use **File > Open Folder** to open the `tbs` folder, then open a new terminal. |
| *The file is locked*, or *is being used by another process* | The game is still running. Close it and try again. |
| No **Solution Explorer** | In the **Explorer**, click the **...** at the top and tick **Solution Explorer**. If it isn't in the list, the C# Dev Kit isn't installed (step 4), or you opened the wrong folder. |
| VS Code asks which project or debugger to use | Choose **C#**, then **TBS.UI**. `TBS.Core` and `TBS.AI` are parts of the game and can't run alone. |
| Red lines everywhere, but the game runs | VS Code is still loading, or got confused. Press <kbd>Ctrl</kbd>+<kbd>Shift</kbd>+<kbd>P</kbd> and run `Developer: Reload Window`. |
| *Permission denied* or *403* when you publish or push | You cloned the project itself, not your fork. See [Share your change](#share-your-change). |
| *Make sure you configure your "user.name" and "user.email"* | Do point 3 under **Once** in [Share your change](#share-your-change). |
| The game closes, or says it crashed | Look in the newest file in `%LOCALAPPDATA%\TBS\logs` (paste that into File Explorer's address bar). Also check [Direct3D 12](#before-you-start) and update your graphics driver. |
| Windows says it only installs apps from the Store | Windows is in *S mode*. Leaving it is free but can't be undone, so ask the computer's owner first. |

Still stuck? [Open an issue](https://github.com/EricSnow/tbs/issues/new) and say which step you were on, what you did and the exact error. There are no silly questions, and your question may improve this page. Check first that nothing you paste shows personal details: file paths often contain your Windows name.

## Words you will meet
| Word | What it means |
|---|---|
| **Branch** | A separate line of work, so your change doesn't mix with others |
| **Build** | Turn code into a program that runs |
| **C#** | The programming language TBS is written in |
| **Clone** | Download a project with all its history |
| **Commit** | Save a step in the project's history, with a message |
| **Debug** | Find out why a program does something wrong, often by pausing it |
| **Fork** | Your own copy of a project on GitHub |
| **GitHub** | The website where the project lives |
| **MonoGame** | The library TBS uses to draw, play and read the keyboard and mouse |
| **Pull** | Get the newest changes from GitHub |
| **Pull request** | Asking for your change to be added to a project |
| **Push** | Send your commits to GitHub |
| **Repository** (repo) | A project's folder, with its history |
| **Solution** | The list of projects that make up TBS: the file `TBS.sln` |
| **Terminal** | A place to type commands |

## Where to learn more
* [C# for beginners](https://dotnet.microsoft.com/learn/csharp), from Microsoft: free lessons and videos.
* [VS Code's screen, part by part](https://code.visualstudio.com/docs/getstarted/userinterface).
* [Hello World on GitHub](https://docs.github.com/en/get-started/start-your-journey/hello-world): practise branches and pull requests on a project of your own.
* [MonoGame's 2D game tutorial](https://docs.monogame.net/articles/tutorials/building_2d_games/), for making a game of your own.
* [`INSTALL.md`](INSTALL.md): log files, test coverage and more about TBS.
