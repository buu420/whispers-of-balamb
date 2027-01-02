# Whispers of Balamb

Version 0.1.247 Beta adds screen reader support to **Final Fantasy VIII Remastered** on Windows and Linux through Steam Proton. Use the [Steam edition](https://store.steampowered.com/app/1026680/) in English, French, German, Italian or Spanish, build 8131267.

[Download the Windows installer ZIP](https://github.com/buu420/whispers-of-balamb/releases/download/v0.1.247/WhispersOfBalamb-v0.1.247-beta-windows.zip) · [All downloads and checksums](https://github.com/buu420/whispers-of-balamb/releases/tag/v0.1.247) · [Report an issue](https://github.com/buu420/whispers-of-balamb/issues)

## Choose one installation method

On Linux, follow the [Proton and Linda setup instructions](https://github.com/buu420/whispers-of-balamb/blob/v0.1.247/LINUX.md#install).

On Windows, close the game and its launcher. The game needs the [Windows x86 .NET 9 Runtime](https://dotnet.microsoft.com/en-us/download/dotnet/9.0) and the launcher needs .NET Framework 4.8. Choose **x86** even on a 64-bit PC. No separate installation of Reloaded II, Prism or narration is necessary.

### Amethyst Accessibility Mod Manager on Windows

1. Enable the buu420 catalog and Beta releases. Refresh Mods.
2. Find **Whispers of Balamb (Beta)** for Final Fantasy VIII Remastered. Choose Install.
3. Allow the pre-install script. It verifies the supported files and prepares an accessible launcher from your original launcher in the manager's temporary folder. Amethyst records the installed files and backs up the originals. Use Amethyst to update or uninstall.

### Windows ZIP

1. Download the ZIP ending in **beta-windows.zip**. Extract it outside your game folder. GitHub's automatic source archives contain code only.
2. Run **Install.cmd**. Select the game folder if prompted. It contains FFVIII.exe and FFVIII_LAUNCHER.exe. You can also pass the quoted folder path to Install.cmd.
3. Keep the extracted folder. Run **Restore.cmd** to remove this installation and restore backed-up files. Use the same installation method to update. Restore before switching methods.

### Linux (Steam with Proton)

Install through Accessibility Mod Manager for Linux 2.0.20 or newer. It selects the separate Proton package with Prism 1.0.0-rc1. Speech requires the [Linda](https://github.com/getlinda/linda) screen reader. This beta does not support Orca alone or Steam Deck.

1. Start the game once from Steam and quit, so Proton creates its prefix. Close Steam if the manager asks.
2. Set up Linda's services in the game's prefix once: `linda --setup-wine --wine-prefix "<Steam library>/steamapps/compatdata/1026680/pfx"`.
3. In Steam, add Linda's variables in front of `%command%` in the game's launch options (see [Linux support](https://github.com/buu420/whispers-of-balamb/blob/v0.1.247/LINUX.md)). The manager keeps them when it adds its own launch text.
4. In the manager, enable the buu420 catalog and Beta releases, find **Whispers of Balamb (Beta)** and choose Install. Start Linda, then the game from Steam.

The manager removes the mod and its launch text when you uninstall. The original launcher is never changed. Requirements and what has been tested are in [Linux support](https://github.com/buu420/whispers-of-balamb/blob/v0.1.247/LINUX.md).

Setup checks the original game and launcher and stops on conflicting files. If another mod owns dinput8.dll, keep a backup and resolve the conflict first. The Japanese executable and the non-remastered PC edition are unsupported.

## First launch

Start your screen reader, then start the game normally from Steam. Use Tab and Shift + Tab in the launcher. Prism speaks menus, dialogue, battle commands and targets, shops, save and load screens, and Triple Triad. Some story scenes require movement. Follow the spoken movement prompt in the hallway with Quistis.

Press Escape for the System Menu, open Game Options and move to **Accessibility** at the bottom. Use Confirm and Back as usual. Up and Down select an option. Left and Right change it. Adjust beacon and notification volumes, turn descriptions on or off, or reset room and enemy descriptions. Confirm a reset twice within 15 seconds.

## Speech language and audio descriptions

Open **Game Options → Accessibility → Speech language**. From the top, press Up twice. Use Left or Right to choose **Game language**, English, Français, Italiano, Deutsch, Español, 日本語 or Polski. The change applies immediately. Game language follows the launcher setting when the mod starts.

For **Japanese speech**, keep the game itself on one of the five shared-engine languages and choose **日本語** inside Accessibility. The separate Japanese engine is unsupported. Changing speech leaves game dialogue in the original game language. Some prompts can still contain English. These beta translations are machine-assisted and need feedback from fluent players.

English keeps the recorded descriptions. The other six speech choices send translated movie, credits, room and battle descriptions through Prism. Set the reading voice, speed and speech volume in your screen reader. Long lines may overlap or be interrupted by dialogue. Each language has its own room and battle history.

### Polski

Wybierz **Game Options → Accessibility**. Od pierwszej pozycji naciśnij dwa razy strzałkę w górę. W opcji **Speech language** wybierz **Polski**. Ustaw polski głos w czytniku ekranu. Mod będzie odczytywać komunikaty oraz audiodeskrypcję po polsku.

Aby grać z polskimi dialogami, użyj osobnego [spolszczenia Balamb.pl](https://balamb.pl/projekty/final-fantasy-viii-pl/) dla wersji **Remastered (Steam)**. W programie uruchamiającym wybierz angielski język gry. Po ponownym uruchomieniu gry **Game language** automatycznie rozpozna spolszczenie 1.0. Zmiana języka mowy nie zmienia języka samej gry.

Polish mod speech and all 399 descriptions work independently of the fan patch. With Balamb.pl Steam Remastered 1.0 installed separately and English selected in the launcher, **Game language** recognizes the translation on startup. The reader uses its Polish font and text codes even if you choose another speech language. Other translation versions or repacks may need separate support. The game translation and its installer are not included.

## Navigation

DualShock 4 (PS4), DualSense and DualSense Edge can use USB or Bluetooth. The mod reads PlayStation navigation controls directly or through an Xbox layout in Steam Input. With Steam Input you may hear Xbox prompts. If ordinary movement or game buttons do not work, enable Steam Input. The Windows Bluetooth changes have been tested with simulated DualShock 4 reports. Physical controller feedback is welcome.

While holding **L2** or **LT**, browse with the D-pad and move manually with the left stick. You can release the trigger first without sending the held direction to the game. Release both, then press the D-pad again to move normally.

From **All targets**, press **Home** or hold **LT / L2** and tap **D-pad Left** once for **Story**. Browse current story interactions and the next reachable exit toward them. Select again after crossing an exit. All categories include reachable destinations across the current room, even when the camera has scrolled past them. The Exits sound plays as you approach a crossing and once when you arrive. Prism also reads the area name when it is available. Change its volume in **Game Options > Accessibility**. Story may be empty when no route is confirmed.

In **Galbadia Garden**, follow Story through the turnstile to the reception room. Talk to Zell first, then check Story for the remaining conversations. After the last one, follow the prompt toward the door. In the hall where exits disappear, choose **Continue down the hall** to trigger the next scene. On the way back, follow Story through the gate to Quistis.

On **Monterosa Plateau**, select **Galbadia Garden Station** in **Story**. Follow the beacon or use auto-walk. At the station, choose the attendant in Story and press Confirm to hear the fare. Choose Yes to spend 3,000 gil. On board, use Story to join the group. After the train starts, take the **Train corridor**. When the scene ends, return to the **Passenger car**. At Deling City, follow **Station hall** and **Escalator up**, then check Story for the party member to talk to. The platform announcements can play while you navigate.

In **Deling City**, go to **Places** from All targets with **Home** twice or **LT / L2 + D-pad Left** twice. Use **Page Down** or **LT / L2 + D-pad Down** to hear the **Junk shop** first, then the **Item shop**. Each choice names the next exit. The shops share a street and have separate doors.

Choose **Delete** or **LT / L2 + A / Cross** for the beacon. For auto-walk, use **Shift + Delete** or **LT / L2 + X / Square**. Places remembers your destination in the city. Movement stops at each crossing. Start guidance or auto-walk again in the next area to continue. Walking into the shop opens its menu.

In the **Tomb of the Unknown King**, you can also use **Places**. From All targets, press **Home** twice or hold **LT / L2** and press **D-pad Left** twice. Press **Page Down** or **D-pad Down** with the trigger held to select **Brothers**. Each step names your current goal and the next passage. Start the beacon or auto-walk again after each crossing, even when corridors look the same. If you take a different turn, the next step adjusts. Press Confirm at the water lever and gear wheel. Inside the two encounter rooms, Story lists the optional battle and keeps the return exit available during the ID mission. Objects lists the statue or central platform. Auto-walk stops before the trigger. Walk forward when you are ready to fight. After both fights, Brothers leaves the list.

During the **Deling City assassination mission**, check **Story** again after changing teams, crossing a room or using an object. In the study, take a glass before examining the statue. In the sewers the same background can represent different passages. Follow the next Story target for your bank and floor. Grated doors are labeled by position. Press Confirm at a grate. At a ladder or wheel, hold Confirm and move in the direction you hear. On a ladder use Up or Down to climb, including after a screen change. After the rifle scene, the gate team needs the full sewer circuit. Lowering the folded ladder opens a shortcut from the mansion side. At the gateway, climb to the top floor and operate the switch when prompted.

For the student ID, follow Story to a party member at the station, then to the mansion guard. After he gives you the map, Story leads out of town. In the tomb, inspect the sword at the first junction and remember the student ID. When the inscription appears, Story prioritizes the return trip. After loading a save, both directions are available on the world map because the game does not record whether you read the sword. At the guard, choose **Ready to answer** and follow the game's digit prompts.

In **Laguna’s Winhill dream**, use **Story** at each stop. From All targets, press **Home** once, then **Page Down**. On a controller, hold **LT / L2** and press **D-pad Left** once, then **D-pad Down**. Follow Ellone to the pub and speak to Kiros. You can ask questions before choosing **Let’s talk later...** to start work. Check Story again after each conversation or battle. On patrol, walk through the marked spots. After your report, talk to Raine and return to the bed in the vacant house. Auto-walk turns you toward the bed. With the beacon, face up. Press Confirm and choose Rest when ready.

In **Trabia Canyon**, if you take the break before the battle, Story guides you back from the save point to the dragon. In **Esthar**, use Story again after each conversation with the guards or prisoners and each pass beside Dr. Odine. Follow the lifts, check Story after using each panel and return downstairs once the lock opens. You choose the dialogue options and operate the controls yourself.

On the **world map**, use **Places** to hear destinations grouped by continent. From **All targets**, press **Home** four times or hold **LT / L2** and press **D-pad Left** four times. Use **Page Down / Page Up** or the held trigger and **D-pad Down / Up** to browse. You hear the continent first, for example “Centra. Centra Ruins landing.” **Regions** still lists terrain and local area pairs.

After the memories at Trabia, board Balamb Garden. From **All targets**, press **Home** once or hold **LT / L2** and press **D-pad Left** once for **Story**. Select **Centra. Galbadia Garden near Edea’s house**. Start the beacon with **Delete** or **LT + A / L2 + Cross**. Steer and accelerate manually. Approach the other Garden to start the scene. There is no need to get off for this step.

Places offers destinations for your current travel mode and story progress. On land you can walk to an entrance. While piloting, select a landing, get off when prompted, then choose the walking destination. A vehicle change can change the list. On a controller, hold **LT / L2** to hear the current selection.

On foot, use **Vehicles** to find the parked Balamb Garden on the world map. From **All targets**, press **Home** three times or hold **LT / L2** and tap **D-pad Left** three times. Browse with **Page Up / Page Down** or the held trigger and **D-pad Up / Down**. Use **Delete** or **LT + A / L2 + Cross** for the beacon, or **Shift + Delete** or **LT + X / L2 + Square** to walk back. Press **Confirm** when you hear the boarding prompt.

When piloting the Garden, select a landing site and start the beacon. Steer manually. Near the selected site, listen for a short high tone and “You can get off here. Press Confirm.” Press **Confirm** to disembark. If you drive past it, start the beacon again to check your new position. Notification volume controls the tone.

**Story** now covers the concert, the trip to the bridge, the search in occupied Balamb and the trip toward Trabia. In the Garden, choose **Trabia shore** for the beach approach or **Trabia Garden landing** for the closer stop on land. On Winter Island, follow Story out of Shumi Village and use Vehicles to return to the Garden.

On the **world map**, choose **Regions** to find a type of terrain in a named area. From **All targets**, press **Home** twice or hold **LT / L2** and tap **D-pad Left** twice. Use **Page Up / Page Down** or the held trigger and **D-pad Up / Down** to browse the nearest reachable pairs first. You might hear “Forest, Balamb – Alcauld Plains” or “Beach, Balamb – Rinaul Coast.”

Use **Delete** or **LT + A / L2 + Cross** for the beacon. On foot, **Shift + Delete** or **LT + X / L2 + Square** starts auto-walk. Guidance ends when you enter the selected terrain in that area. If you're already there, it announces arrival immediately. Vehicles use manual steering. A different travel mode can change which regions you can reach.

On the **world map**, browse reachable destinations in all directions. Fixed entrances can stay in the list beyond the loaded terrain. The mod reads the world mesh from your installed game and checks the current story and travel mode. Outside Balamb Garden before the exam, choose **Story**, then press **Page Down** or hold **LT / L2** and press **D-pad Down** to find **Fire Cavern**. You can turn or zoom the camera without losing your selection. Nearby sounds stay local. Close the full-screen map to resume browsing. After a battle, select the destination again and restart auto-walk.

In the first Fire Cavern room, select **Deeper into the cavern** in Story. Use **Exits** to find the way back. Battles and conversations can interrupt your walk. When movement returns, select the route again and restart guidance.

When two exits share a name, listen for a number after the destination. The numbers follow the exits in the room even when the nearest one changes. An exit with no confirmed name is still called **Exit** followed by a number.

The beacon follows a moving person while you steer. Auto-walk keeps pace with the running boy in Garden. Start auto-walk with **Shift + Delete**, **LT + X** or **L2 + Square**, then release the trigger and button. When you hear **Tap Card repeatedly**, tap your usual Card button (X on Xbox or Square on PlayStation) until the challenge opens. You choose whether to play. If he leaves between laps, guidance pauses until he returns. Manual movement or the usual stop command cancels the chase.

For the mission to Timber, use **Story** at the ticket check, then select the platform and boarding point. Choose the next target after each crossing or scene. In the hotel bar, go to the waitress, approach the piano, then return to the table. In Julia’s room, move south toward her when control returns. Select Julia again after the conversation pauses.

**Timber train mission**

After the briefing, use Story to return to the front car. Talk to Watts and select Yeah. Approach Rinoa on the first roof, then select Next train car for each crossing and follow the jump prompt. Down takes Squall to the panel. Up takes him back when the game allows it. After both couplings, talk to Rinoa in the front car.

Listen for four separate digits. They repeat at the entry prompt. Use your usual controls in the order given. **1** is Cancel, **2** is Confirm, **3** is Card and **4** is Menu. The screen reader announces the result. The guards and lookout calls use sounds so they won't talk over the digits.

Hold **Rotate Camera Left** (L1 or LB) at the first coupling or **Rotate Camera Right** (R1 or RB) at the second to watch the windows. The second car has no lookout calls. Adjust Notifications in Accessibility to change the volume.

- **Low tone** means a blue guard is approaching or a lookout has warned you about blue.
- **High tone** means the same for the red guard.
- **Two quick pulses** mean both guards were seen moving away. If you miss a turn or lose sight of a guard, you may hear no return cue.

Silence does not mean the way is clear. The double pulse reports movement and cannot guarantee enough time for another code. You control climbing and entry, and the timer keeps running.

**Timber after the train mission**

After the battle and party selection, follow **Story** back to Watts in the front car. In town, choose the next Story target at each crossing. From Timber Maniacs street, take the railway bridge toward the pub stairs. In the pub, talk to the Drifter. When he moves, Story switches to the back alley.

If a conversation interrupts the walk, select **Alley stairs** and start auto-walk again when it ends. Continue to the TV station walkway and approach the outdoor TV.

For an optional stop, enter Timber Maniacs and take the **Side room** exit from reception. When the darkroom draw point has stock, select **Draw point** under **Objects**. Use the beacon or auto-walk, then press Confirm yourself. The game identifies the spell when you examine the point.

**Leaving Timber**

After the broadcast, follow **TV studio** until the scene changes. Retrace the walkway and alley through the pub to **Timber Maniacs street**. If the party stops to talk on **Alley stairs** or **Back alley**, select the route again after the conversation. Use **Residence** there. Upstairs, talk to Quistis twice. Then choose **Downstairs** and head for the street. After choosing your party, select the street again.

Follow **Railway bridge** for the ticket scene, then **Railway walkway**, **Train platform** and **Train boarding**. Choose **Get on**. Choose **Train corridor** and then **Passenger car** to come back. This short trip unlocks Zell’s next dialogue. Talk to Zell and choose **Leave him alone** when you want to continue. On the world map, select **Yaulny Canyon forest**.

**Laguna’s second dream**

Choose **Story** again after battles and area changes. The first target is the way forward. At the excavation site, take **Ladder down** and follow the tunnel to the cave junction. Use **Rocky slope**, **Lit tunnel**, **Save point room** and **Cliff path**. Use the ladder controls yourself if the game pauses on a ladder. After the dream, select **Galbadia Garden** on the world map.

For the optional route, cycle past the first target. Entries starting with **Optional** include detours. Follow the ramp to the hatch room, then use the lower tunnel and the ladder to approach the other side from the upper path. The old keys, hatch levers, detonator switches and boulder are offered where you can reach them. Choose what to do at each prompt. You can skip the detours and finish the dream.

After the Dollet exam, follow **Story** to Seifer and then take the elevator to the second floor. Enter the second-floor hallway and wait there for the results. Talking to Zell is optional. After dismissal, you can speak to Cid before returning to the classroom hallway.

After the Fire Cavern, go back to **Balamb Garden**. When Quistis asks you to change, use **Story** at each crossing. Follow **Garden entrance** through reception and Garden Hall toward the dormitory. In **Squall's room**, walk to **Bed**, confirm and choose **Get changed**. Follow Story back through **Dormitory common room** and **Dormitory exit** to the lobby scene.

During the SeeD exam, **Story** leads from the briefing to the parking lot. After the driving instructions close, listen for the first turn. Select **Balamb** and turn on the beacon with **Delete**, **LT + A** or **L2 + Cross** for steering cues. You control the car. At the harbor, follow **Pier** and **Board the vessel**. After Seifer sends you outside, choose **Deck door**.

In Dollet, choose **Save point** in **Objects** to walk up the stairs to it. For the mission, choose **Story**. Follow the streets toward Central Square. After an encounter, select the next target when control returns.

**People** uses character names or roles. For example, the classroom includes Quistis and members of the Trepe fan club. Left and right for people sharing a role refer to their positions on screen.

- **Home and End** change categories. **Page Up and Page Down** change targets. With Num Lock on, **numpad 7 and 1** change categories and **numpad 9 and 3** change targets.
- **Delete** toggles a directional beacon. With the beacon alone you control movement.
- **Shift + Delete** starts or stops auto-walk to a selection on foot. Move manually at any time to take over.
- On a controller, hold **LT or L2**. D-pad Left and Right change category. Up and Down browse targets. **A or Cross** starts the beacon, **X or Square** starts auto-walk, and **B or Circle** stops guidance. Release the trigger before browsing again or pressing Confirm to talk.
- When the selected person or object is ready for Confirm, guidance stops and Prism says “Press Confirm to talk” or “Press Confirm.” Press the game's usual Confirm button yourself. If a person has moved away, start guidance again.
- Auto-walk stops after crossing a selected automatic exit. It follows turns and stairs, tries to pass people and can wait up to three seconds for the route to clear. If it stops, reposition and try again. Battles, cutscenes, opening a menu and switching windows interrupt walking.

In **Dollet’s Central Square**, select **Scout behind the cars** in Story. Walk into the upper right of the square to start the fight. After Squall gives the all-clear, select Seifer, talk to him and wait in the square. When the view changes, approach Seifer again and follow his orders. Select **Bridge** once the squad moves out.

In **GF > Learn**, Prism says “Selected” for the ability currently earning AP. Move to a different ability and press Confirm to choose it. You will hear the new selection even if the cursor stays still.

### Dollet evacuation

During the escape, Prism gives the forward direction and your position on the screen. Story includes the mountain path beyond the tower. If you’re moving manually on the steep path, hold Cancel to walk downhill. The machine has a directional double knock that speeds up as it approaches. A lower sound means it is behind you. Adjust Notifications to change its volume.

On the bridge, run right through the first jump. Turn left at the first landing, then turn right when the machine jumps back. Rising notes signal a jump and falling notes signal a landing. The countdown keeps running.

To use **auto-walk**, choose the forward exit in **Story** on each screen and press **Shift + Delete** or **LT + X** (**L2 + Square**). On the steep path, Squall walks downhill automatically. On the bridge, select **Central Square**. Auto-walk turns left at the first landing and heads right when the machine jumps back. Start before the first jump. You can move manually to take over at any time. Auto-walk stops after each crossing and when battle starts. You handle the fight and the escape command.

### After the SeeD exam

Prism reads your SeeD rank when the main menu opens and when you highlight **Status**. The rank appears beside the clock and gil.

After Selphie shows you her uniform, use **Story** to reach **Squall's room**, then select the **Bed**. Press Confirm and choose **Get changed**. Follow **Story** back to the common room, select **Selphie**, release LT or L2 and press Confirm to talk. Auto-walk stops at each area change.

## Menu speech and Triple Triad

In Magic, Junction and ability lists, Prism reads the selected entry and any quantity before the description. For example, you’ll hear “Blizzard, 7. Ice magic damage/one enemy.” Confirmation questions still come before the answer.

In Triple Triad, listen for **Your hand**, **Opponent’s hand** and **Cards on the board**. On the board, Prism gives the position, card name and current control before the ranks. If a card changed sides, it tells you who played it. For example, “Row 2, middle. Geezard. You played it. Your opponent controls it.” Face-down cards stay hidden.

## Battle

When you hear **Limit Break available** on Attack, hold Right and press Confirm. The first entry on the character's Limit Break page in Status also explains the controls. **Pull Trigger** defaults to **R1** on PlayStation, **RB** on Xbox or **J** on keyboard. If you remapped it, check **Rotate Camera Right or Pull Trigger** in the keyboard or controller settings.

- **Squall, Renzokuken**. With the indicator on and Auto Trigger off, the low tone gives advance warning. Press Pull Trigger once on each high tone.
- **Irvine, Shot**. Choose ammunition and a target. Tap Pull Trigger repeatedly during the countdown. Each shot uses ammunition.

When Squall uses a normal attack, press **R1** on PlayStation or **RB** on Xbox as soon as you hear the short high tone. You still time the press yourself. Try it at normal battle speed first. Audio delay and faster play can make timing harder.

**Game Options > Accessibility > Gunblade timing tone** starts on. Use Left to turn it off and Right to turn it on. **Notifications** controls the volume. The cue is silent with automatic trigger enabled. Renzokuken keeps its separate cues.

Choosing a target reads the enemy name even with the optional target list closed. A number distinguishes targets in a group. In Status, open the Limit Break page and move the cursor to read a setting, finisher or learned move. Zell’s commands use action names such as Cancel and Confirm. A plus sign means to press the two controls together.

With the party visible, hold **LT or L2** for current and maximum HP. D-pad Left and Right select a party member. Up repeats HP. Down reads active effects. Battle time continues. LT + RT still flees.

## Beta coverage

The scripted SeeD departure at the parking lot and gate uses Prism in every language. The movie description setting controls these lines. The 399 recorded clips include 365 lines for 104 movie tracks, 20 lines for the credits, nine early room descriptions and five enemy descriptions. Leave an enemy selected to hear a supported description. Movies replay on each viewing. Rooms and enemies play once per speech language until reset. More rooms, battles, routes and menu states need player testing.

For controller reports, include the model, USB or Bluetooth, whether Steam Input is enabled and what you hear when you hold LT or L2 while you can move. The log records the mod version, the Sony controller family and input format when detected, the first controller navigation command and the first time each keyboard navigation action reaches the mod. If keyboard browsing fails, include your keyboard layout, screen reader and whether the Num Lock alternatives work.

Please report the area, menu or battle, what you pressed and what you heard. Keep saves and personal information out of public reports.

## Source and credits

[Build instructions](https://github.com/buu420/whispers-of-balamb/blob/main/BUILD.md) · [GPL-3.0](LICENSE) · [Third-party notices](notices/README.md)

Whispers of Balamb is a community accessibility mod by buu420. Thanks to [Lethal-Lawnmower](https://github.com/Lethal-Lawnmower) for the Proton and Linda support in [PR #2](https://github.com/buu420/whispers-of-balamb/pull/2). Thanks to the Blind Soldier and Resonance projects for the launcher, loader and navigation work. Audio descriptions generated with ViddyScribe (https://viddyscribe.com). Movie scripts were reviewed and the voice recordings were produced locally. The game and its trademarks belong to their respective owners.
