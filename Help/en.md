# StudioInventory – User manual

StudioInventory manages your home studio: devices, software, files, wiring and values. This manual explains every part of the program. In the program, **F1** opens the help in a separate window at the section for the page you are on.

## Getting started {#start}

There are two ways:

- **Installer** (StudioInventory_Setup_vX.exe): the setup asks whether to install for **all users** (under "Program Files", with administrator rights) or **only for you** (without administrator rights) and creates a Start menu entry and, if you like, a desktop shortcut. A newer setup updates the existing installation; "Apps & features" uninstalls it. The uninstaller asks whether the application data in AppData (`%LOCALAPPDATA%\StudioInventory` with settings and cache, `%APPDATA%\StudioInventory` with the default data folder) should be deleted as well – by default it is kept. If an inventory is stored there, it asks a second time explicitly. A data folder chosen in the settings outside AppData, e.g. the project folder in Synology Drive, is never deleted. The setup also installs the **Localization** folder (language and help files) into the program folder and creates the demo data in the application folder – only if there is no data there yet and no other data folder is chosen; an update never changes existing data.
- **Single file** (StudioInventory.exe): no installation, e.g. start it directly from a Synology Drive folder.

**Updates:** at start-up the program asks GitHub in the background for a new version. If there is one, it shows the changes; **Install now** downloads the new setup for an installation and updates silently (in the same mode, all users or only you), for the single program file the EXE is replaced after closing – then the program restarts. Beforehand the downloaded file is compared with the SHA-256 checksum from the release (SHA256SUMS.txt); if it does not match, nothing is installed. If the program is digitally signed (publisher "DoeKlong"), the update must be signed with the same certificate. So that Windows shows DoeKlong as a verified publisher, run `DoeKlong-Zertifikat-installieren.cmd` from the program folder once per computer via right-click "Run as administrator". "Later" asks again at the next start, "Skip this version" only for the version after. Under Settings → **Updates** you switch the check off per computer and search for updates immediately. The repository is public, no access token is needed.

The program stores the data for each user in that user's AppData folder: **%APPDATA%\StudioInventory** with the **Data** folder (database, images, backups) and next to it the storage folders (Manuals, Rechnungen, Software, Firmware, Treiber, Presets, Samples, Localization, Skins). In the settings you can choose a different data folder instead – if it is inside a synchronised folder such as Synology Drive, you work with the same data on several computers.

- The navigation is on the left, the content of the selected page on the right.
- Almost every list can be searched and filtered; clicking an entry opens its details.
- Changes are saved immediately. When you close the program, a backup is created automatically.
- If the inventory is open on another computer, a notice appears at start-up so that no changes are overwritten.

## Overview {#overview}

The start page shows your studio at a glance:

- **Key figures:** devices, device images, wishlist and Eurorack modules. Clicking "Device images" opens the image gallery.
- **Recently edited:** the devices changed most recently.
- **Wishlist highlights, Eurorack overview and data status** (e.g. missing images or links). Clicking the data status opens "Check data quality".
- **Notice bars** appear for new invoices, new files in the storage folders, maintenance due, subscription renewals and available firmware updates – and when the second backup target has not been backed up for 14 days.

## Devices {#devices}

The device catalog contains all devices of your inventory.

- **Search** by manufacturer, model, category or inventory ID; **filter** by category and status; **sort** e.g. by "Recently edited".
- Switch between **list and tile view**. On the right, a preview shows the selected device with "Open details" and "Edit everything … (F2)".
- **New device:** enter name, manufacturer, category, status, price, purchase date, warranty, serial number and more.
- **Take over from a shop:** in the "New device" dialog, paste the link of a product page (e.g. Thomann, Music Store) and click "Fetch data" – name, manufacturer, category, price, description, specifications and product photo are taken over. A copied link is recognised automatically. "Search at …" opens the search of your favourite shops.
- **Status:** in inventory, lent, in repair, for sale, sold or wishlist.
- The **heart icon** marks favourites.

### Image gallery {#images}

All device images as tiles with search and filters. Clicking a tile opens the device.

## Device details {#details}

The detail page brings together everything about a device:

- **Images:** import, drag in from the browser or paste with Ctrl+V; the first image is the title image.
- **Overview and specifications**, **notes** with formatting (bold, italic, lists; saved automatically).
- **Purchase & warranty:** serial number, purchase date, dealer, price, warranty until, receipts.
- **Documents:** manuals, quick start guides, invoices.
- **Firmware:** the entered firmware version with update files, changelogs and update programs. If an update file is newer than the entered version, "Update available" is shown.
- **Software & drivers:** linked editors, drivers or soundsets. "Link" selects existing software or creates new software; one piece of software can belong to several devices.
- **Sounds & presets:** SysEx files, presets and sample packs with a note (e.g. "bass for song X").
- **Links, maintenance & care.**

**Edit directly in the card:** overview, specifications, purchase & warranty, firmware version and links have a **pencil** at the top right. A click turns the card into a form; "Save" (or Enter) applies, "Cancel" (or Esc) discards. Documents, firmware files, software, sounds, maintenance and notes are edited directly in their card as before. **Images** are added in the image card: "+" next to the thumbnails, Ctrl+V or drag onto the image.

Only three actions remain at the top: **Research ▾** (online research, manufacturer research, Kleinanzeigen), **Lend** or **Take back** and **Sell**, and **More** with "Export as PDF", "Edit everything … (F2)" – all details in one window, including connections, studio plan, rack & power – and "Delete device …". The back link returns to the page you came from.

### Online research {#research}

Finds images, description and used prices (Reverb) as well as Eurorack data (ModularGrid) – free of charge. You check every suggestion before applying it.

### Manufacturer research

Ready-made browser searches for the product page, manual PDFs, software and firmware downloads and YouTube videos; the YouTube search can be saved as a link on the device.

### Maintenance & care

Entries such as string change, setup or cleaning with date and cost. With a reminder (in months), the device appears in time under "Maintenance due" on the overview.

### Loans {#loans}

Who has which device and since when?

- **Lend** (button in the device details): to whom (known names are offered), optional contact, date, **return by** and a note (e.g. accessories). The device gets the status "Lent".
- **Marking:** the device catalog shows "Lent to …", overdue returns are red. The catalog search also finds the name. In the overview a notice lists all lent devices (overdue first); "Lent devices" opens the catalog with this filter, as does the command in the search (Ctrl+K).
- **Take back:** date and **return note** (e.g. "all fine" or "scratch on the case"); the status from before the loan is restored.
- **History:** the "Loan" card in the device details shows the current loan and all earlier ones with their note; every entry can be edited.
- If the status is changed away from "Lent" in the device editor or via multi-select, the loan counts as returned.
- In the WebView, "Loan (to whom, since when)" can be switched on (off at first).

## Wishlist {#wishlist}

Devices you have your eye on – with target price and dealer link.

- **New wish** works like "New device", including taking over data from a shop link.
- **Shop, Kleinanzeigen, Price comparison:** opens the product page, the search on kleinanzeigen.de or the search in your favourite shops.
- **Bought** moves the wish into the inventory with one click.
- **Delete** (bin icon on the wish) removes a wish after confirmation, including images, notes and offers found; the backup "vor-loeschen" is created beforehand.

### Price alert {#pricealert}

The app watches the prices of your wishes and tells you when something happens.

- **Sources:** the shop links on the wish (e.g. Thomann), the search in your **favourite shops with a search address** (Settings → Shops; the app picks the matching item from the results and remembers it) and **kleinanzeigen.de** (all of Germany, offers only).
- **Alert** when an offer is **at or below the target price** (the price on the wish), when a shop price or an ad has **become cheaper** and for every **new Kleinanzeigen ad** since the last check. On the very first check of a wish, only offers below the target price count.
- **When:** automatically in the background at start-up, at most once a day, and any time with **Check prices** on the wishlist.
- **Display:** on the wishlist each wish shows the cheapest shop price and the number of Kleinanzeigen ads with the cheapest price, plus a badge for new alerts; at the top "x new offers" appears. The overview shows a "Price alert" notice.
- **Offers** (button on the wish) lists all offers found with price, previous price, location, date and "Shipping possible"; "Open" shows the offer in the browser, "Hide" permanently hides an unsuitable ad. There you also set an **own search term** and **exclusion words**, switch the price alert off for the wish and see the **price history** of the shops. Closing the window marks the alerts as seen.
- **Filtered out** are wanted ads, defective devices and items for tinkerers (by words in the title), plus accessories and bait offers via the price limit: ads below 30 % of the target price (adjustable). A "Hydrasynth with Decksaver" therefore stays in.
- **Settings → Price alert:** automatic check, Kleinanzeigen and shop search on/off, limit for accessories, "Check prices now" and the log of the requests (online.log).

### Wishes from the phone (Telegram) {#telegram}

Spotted something on the go? Send it to your own Telegram bot – the app picks it up.

- **Setup (once):** in Telegram open @BotFather, send /newbot, choose a name and copy the access key (token). Paste it under Settings → Wishes via Telegram and click "Save and check"; then "Connect" and send /start to your bot. The key is stored encrypted on this computer only – enter it again on the second computer.
- **Send:** a shop link (e.g. via "Share" in the Thomann app) or a device name, optionally with a target price: "Moog Labyrinth up to 650 €". A number with € or EUR, or after "up to", "max." or "bis", counts as the price – model numbers like "Behringer 2600" stay part of the name. /hilfe shows a short guide.
- **Fetch:** at start-up and then every 15 minutes while the app is running (can be switched off), or with "Fetch now". The bot replies with "📥 In the wishlist inbox: …".
- **Take over:** the wishlist shows "x wishes from the phone", the overview a notice. "Take over" opens "New wish" with name, target price and – for a shop link – the data from the product page; "Discard" deletes the entry. Afterwards the price alert applies to the wish automatically.
- Only messages from the connected chat are accepted. Telegram keeps unread messages for about 24 hours – if the app was off longer, older messages are lost.

### Android app (phone copy) {#android}

Your data stays local in the Windows app. If you like, it puts a **copy for the Android app** into Google Drive.

- **Set-up (Windows):** install and sign in to "Google Drive for Windows". Under **Settings → Android app (phone copy)** switch on "Create the phone copy on this computer" and choose a folder in Google Drive, e.g. "StudioInventory-Handy" in "My Drive". The copy is written when the app closes or with "Update now".
- **Content:** the same sections and details as the WebView (Settings → WebView). Licence keys, credentials, invoices and manuals never go into the copy.
- **Install the Android app:** load the file `StudioInventory_Android_v….apk` onto the phone and open it; Android asks once whether apps from this source may be installed.
- **First start:** "Choose the phone copy in Google Drive" (button text in German) and tap the file `StudioInventory-Handy.zip`. The app remembers the file, fetches the latest state at start-up and also shows it offline. "Aktualisieren" at the top reloads it.
- **New wish on the phone:** "Neuer Wunsch …" – name, target price, link, note – "Weiter" and choose the folder **vom-handy** next to the phone copy as the location. The Windows app fetches the wish at start-up and every 5 minutes into **Wishes from the phone** on the wishlist, where you take it over or discard it.
- The first version of the Android app is in German only.

## Sales {#sale}

Devices with the status "for sale".

- **Price suggestion** from the median of Reverb used prices.
- **Ad text** for Kleinanzeigen: choose condition, contents, shipping and price – the text is created automatically. It appears in the selected language.
- **Sold:** enter revenue and date; the device moves into the sales history.

## Eurorack {#eurorack}

Your cases at their real width (e.g. 2 × 140 HP) with all installed modules.

- Move modules by **drag & drop** – within a case, between cases and into the virtual rack "Not installed".
- Clicking a module opens its details.

## Studio plan {#studio}

The wiring of your studio – audio, MIDI, USB and power:

- **Connections per device:** in the device editor under **Connections & studio plan** you create the sockets of a device – audio outputs and inputs (with type, e.g. Line mono), MIDI Out/Thru and In, USB (device port or ports of a hub). "Stereo pair L/R" or "several …" (numbered consecutively) make this quick. For each socket you choose the **device and connection** at the other end; if a suitable connection is missing there, it is created. A cable is stored only once and appears for both devices.
- **Show in studio plan:** can be switched on or off per device. Eurorack modules, software and accessories are hidden by default; switch it on to give a module connections.
- **Function:** normal device, **patchbay, mixer, audio interface, MIDI router or USB hub**. These devices get numbered connections (number in the editor or via "Change number") and their own tab in the studio plan. A **patchbay** has points with **an input at the top** (source) and **an output at the bottom** (destination) – 48 sockets per side are 24 points.
- **Tab per device:** overview as a front view – for the patchbay two rows "Top · inputs" and "Bottom · outputs" with device and connection, for the mixer the channels with source and origin (e.g. "← PX3000 · Point 1 ← Protein · Out 1"). Below it the assignment for editing; changes are saved immediately.
- **Complete signal path:** across patchbays, the editor, the studio plan and "Where is …?" show the whole path, e.g. "Out 1 → PX3000 · Point 1 → RX1202FX · K1". Points in "Separated" mode interrupt it.
- **Racks & power:** create 19" racks with their number of rack units (U) and power strips (optionally with their own U in the rack). You choose the position of a strip freely when creating or editing it from the list of rack units (free and used ones are marked, used ones cannot be chosen) or "no U" for mounting at the back or side. Clicking a free U inserts a device, creates a new strip there or moves an existing strip there; clicking a socket plugs a device in; right-click removes it or pulls the plug. In the device editor under **Rack & power** you can choose rack, top U, height, strip and socket directly. "Still open" shows rack devices without a place and devices without a socket.
- **MIDI channels:** which device receives on which channel – duplicate assignments are highlighted.
- **Where is …?** lists all connections of a device with the other end and the path; below, the devices not yet wired.
- Every tab can be exported **as PDF** (patchbay with front view, racks & power with U and socket assignment).
- On the first start of 1.30.0 the previous assignment is taken over; missing connection numbers are derived from the point or channel.

## Cables {#cables}

The cable stock as **quantities per cable type** and the comparison with the studio plan:

- **Stock:** with "Add cable type" you create e.g. "jack 6.3 mono – jack 6.3 mono, 1 m, 12 pieces" – with plug A and B, length, quantity, colour, storage place and note. You change the quantity directly with − and +. "in studio plan" shows how many are used, "free" the rest.
- **Sockets:** so that the program knows which cable a connection needs, enter the **socket** for every audio connection in the device editor under "Connections & studio plan" (jack 6.3 mono/TRS, XLR, XLR/jack combo, mini jack, RCA …). For patchbay, mixer, interface, MIDI router and USB hub the "Sockets" selection applies to all numbered connections at once. For MIDI and USB the socket already is the "Socket" selection.
- **What do I need?** For every connection in the studio plan the program looks for a matching, free cable type in the stock (a combo socket fits XLR and jack). What is missing is summarised by plug pair – put it **on the wishlist** one by one or all at once with a click. Connections without a socket are listed with the devices concerned.
- **Cables in the studio plan:** every connection with plugs, cable and status (available, assigned, missing, socket missing). Instead of "automatic" you can assign a cable type, e.g. the 5 m cable for the long way. Only cable types whose plugs fit the sockets are offered; if the socket is missing, the selection is locked. "only open" shows only what is still missing.
- **Power cables:** in the device editor under "Rack & power" you choose the power cable of a device from the stock (wall-wart power supplies: "no power cable"); it is then counted as well.
- **PDF / Print:** stock, shortage list and cables in the studio plan.

## Software {#software}

Everything that runs on your computers: DAWs, plugins, sample libraries, editors, drivers and utilities.

- **License:** type, license manager (iLok, Native Access …), account (e-mail), license key (hidden; show/copy), activations, transferability. Passwords are deliberately not stored.
- **Subscriptions:** renewal, cost per year and notice period – notices 60 days in advance.
- **Installation:** on which computer (the current one is marked), path, size, download page, system requirements.
- **Installers:** any number of installer files per software, e.g. for Windows and macOS. The platform is detected from the extension (.exe/.msi → Windows, .dmg/.pkg → macOS, .deb/.AppImage → Linux; for .zip from the file name) and can be changed in the list. The reinstall checklist shows the matching installer per computer.
- **Devices:** one piece of software can belong to several devices (e.g. one driver for two devices).
- **Reinstall checklist:** PDF per computer – first license managers and accounts, then every piece of software to tick off.

## Files {#files}

The "Files" page shows all files of your studio in four tabs:

- **Documents:** manuals, quick start guides, invoices and receipts.
- **Firmware:** firmware entries of all devices with their files; the role of a file (update, changelog, instructions, update tool) can be changed in the menu.
- **Software & drivers:** all software with its installers (per platform) and devices.
- **Sounds & presets:** SysEx files, presets and sample packs with notes.

Every row has a menu (⋯) with Open, Show in Explorer and Remove; "Open folder" jumps to the matching storage folder.

### Storage folders and start scan

Files are kept in folders next to the data folder: **Rechnungen (invoices), Manuals, Software, Firmware, Treiber (drivers), Presets, Samples** (subfolders allowed); the database only stores references. At start-up, the program detects new files and assigns them automatically to the matching device or software – depending on the folder as a document, firmware file, driver or sound. Unclear cases appear in the dialog "Assign new files". New PDF invoices (Thomann, Amazon, Gear4music and others) are read; purchase date, dealer, price and warranty are taken over.

## Statistics {#statistics}

- **Statistics:** total value, estimated market value, value by category, devices by manufacturer and status – with **PDF / Print** as a report.
- **PDF / Print on every overview page:** devices (the list shown, with filter and sorting; plus the **insurance list** with photos, serial numbers, current values and subtotals), wishlist, sales (for sale and sold with revenue), Eurorack (rows, HP position and usage per case), studio plan, software (list shown, by type, without license keys), files (list of the current tab) and statistics. Every report opens a preview with "Save as PDF" and "Print".
- **CSV export** of the inventory for Excel, back up the database and open the data folder under "Export & backup".

## Settings {#settings}

At the top there are links to all sections; while scrolling, a bar with the same links and "Back to top" stays visible.

- **Appearance:** choose a skin (Studio Teal, Light, Vintage Amp, Synthwave, Aluminium) – applies to this computer.
- **Language and "Date & numbers":** take effect immediately, without a restart (see "Language & translations").
- **Storage folders:** change the locations of the seven folders.
- **Shops:** add your own shops with a search address, choose favourites and test the data fetch.
- **Data & backup:** choose the data folder (if the new folder already contains data, the program asks whether to **use** it or **overwrite** it with the current inventory – before overwriting, the existing database is saved in the Backups subfolder of the target folder), **Move data folder** (relocate the data folder and storage folders with all contents to any place; the move runs on restart, existing files at the destination are never overwritten), view and restore backups, set the number of backups to keep, "Check data quality …".
- **Storage folders:** if a storage folder still points to an old or no longer existing location (e.g. after moving the project folder), the program resets it to the default at start-up; deliberately chosen, existing folders are kept.
- **Second backup target:** an additional copy on an external drive (see "Data, synchronisation & backup").
- **Price alert:** automatic check, sources and accessory limit (see "Price alert" under Wishlist).
- **Wishes via Telegram:** connect your own bot (see "Wishes from the phone" under Wishlist).
- **WebView (phone view):** create a web page of the inventory for your phone and choose what it shows (see "WebView").
- **About:** version number and where online data comes from; StudioInventory is a program by **DoeKlong** (logo at the top of the card).

## WebView (phone view) {#webview}

The WebView is a **read-only web page** of your inventory for the phone – e.g. in a shop: "Do I already have this?".

- **Location:** the app writes the page into the output folder – by default the **WebView** folder in the project folder (next to **Data**), freely selectable under Settings → WebView with "Change folder …": `index.html`, `data.js` with the data, preview images in the `img` folder and the files for installing it as an app (`manifest.webmanifest`, `sw.js`, `icon.png`). You add the folder to your web server yourself, e.g. to the Web Station on the Synology.
- **Updating:** automatically when the app closes (can be switched off) or under Settings → WebView with "Update now"; also via the search (Ctrl+K) "Update WebView". "Open in browser" shows the page directly from the PC.
- **You choose what is shown in the settings:**
  - **Sections:** wishlist, sold devices, software, cables, racks & power. "Devices" is always included.
  - **Device details:** images, inventory number, description, technical data, location, power connection, connections from the studio plan, links, serial number, purchase date and dealer, warranty, purchase or target price, market value, asking price and notes. Name, manufacturer, category and status are always included.
  - **Page title**, e.g. the name of your studio.
- **Never exported:** licence keys, account e-mails, credentials and files (invoices, manuals). Prices and serial numbers are off at first – only switch them on if the page cannot be reached freely from the internet (e.g. home network only, via VPN or with password protection of the web server).
- **On the phone:** search field at the top ("Do I already have this?") with a notice whether the device is already in the inventory or on the wishlist; filter by category; tap to open the detail page. At the bottom the tabs Devices, Wishlist, Software, Cables and Racks. The page follows the phone's light/dark mode and appears in the language of the app.
- **As an app on the home screen:** via "Add to Home Screen" in the browser. If the page is served via https, it remembers the last state and also works without a connection.

## Data, synchronisation & backup {#data}

- The database is stored in **Data\inventar.db**. With Synology Drive or similar you work with the same data on several computers – but only on one computer at a time.
- When you close the program, a **backup** is created in Data\Backups (only after changes). You restore a backup via the settings.
- Before larger conversions, the program creates an additional backup of its own.
- If the program detects conflict copies from the synchronisation, it warns you at start-up.
- **Moving the project folder:** you can move or rename the whole project folder (with Data, Rechnungen, Manuals …) at any time – all references are stored relatively. At the next start the program looks for it near the old location; if it does not find it, you select it again with “Select folder …”.

### Second backup target

- Under Settings → **Second backup target** you choose a folder outside the project folder, e.g. on an external drive. The target applies to this computer only.
- The database is backed up there on exit (current version and 30 dated versions). Images and storage folders are synchronised in the background about a minute after start; "Back up now" starts it immediately.
- **Nothing is ever deleted** in the target. If a file disappears from the project folder – e.g. through a synchronisation error – the copy is kept. A changed file only replaces the old one after the old one has been moved to **_Ersetzt\date**.
- The folder **StudioInventory-Sicherung** has the same structure as the project folder and can be opened directly as data folder in an emergency (Settings → Change data folder → the Data folder inside it).
- If the drive is not connected, the backup is skipped; after 14 days without a backup a notice appears in the overview.

### Check data quality

- Available from the overview (data status) and the settings. The report shows: devices without serial number, without receipt, without purchase price or date, without image, references to missing files and possible duplicate entries (same serial number or same manufacturer and name).
- The buttons at the top filter by check. **Open** shows the device in the main window; the window stays open and updates when you return.
- **Hide** hides a notice permanently – e.g. for cables without serial number or several identical Eurorack modules. "Show hidden notices" brings them back.
- **As PDF** creates the report of the open notices.

## Language & translations {#language}

- **Language:** German, English, French or Dutch – switch in the settings, effective immediately.
- **Date & numbers:** format for dates, numbers and prices (e.g. United Kingdom 15/04/2025 · €1,299.00) or automatically matching the language.
- Stored values such as categories and statuses are language-neutral and shown in the selected language.
- **Own translations:** When installed with the setup, the language and help files are in the **Localization** folder in the program folder; files in the Localization folder of the project folder (user directory) take precedence – your own changes are enough there. Without installation (single EXE) only the project folder is used. the **Localization** folder (project folder) contains all language files (**de.txt, en.txt, fr.txt, nl.txt**) and the help (**help-xx.md**) in full – you can edit them directly. One line per text: German text, tab, translation. A new file (e.g. **it.txt**) is a new language. Texts without a translation are noted in **fehlend-xx.txt**. "Reload translations" in the settings applies changes without a restart.
- **Your changes are kept:** at every start the program compares the files with its own version (subfolder **_original**). Entries you changed stay, new program texts are added, your additional entries are listed at the end. A help file you edited stays as well; the new program version is then placed next to it as **help-xx.neu.md**. Back to the program version: delete the line or file. Details are in LIESMICH.txt in the same folder.

## Interface & skins {#appearance}

- **Sidebar:** grouped into Inventory, Studio, Software & files and System. The arrow at the top collapses it to icons (applies to this computer).
- **Search (Ctrl+K):** the search field in the title bar finds devices, software, files (manuals, firmware, sounds, installers), notes and commands such as "New device" or "Back up now". Arrow keys select, Enter opens, Shift+Enter shows a file in Explorer.
- **Device catalog:** in the list view the column headers sort (click again to reverse). With Ctrl/Shift+click or Ctrl+A you select several devices and change status or category, set favourites, create a PDF or delete them (a backup is made first). Keyboard: Enter opens, F2 edits, Del deletes.
- **Device details:** when you scroll, a jump bar appears at the top for images, notes, data, documents, firmware, software, sounds and maintenance.
- **Overview:** all notices (invoices, new files, maintenance, subscriptions, backup) are in one card that can be collapsed.
- **Short messages** at the bottom right confirm actions such as "Backup created" and disappear on their own; a click closes them.
- **Display size:** Compact, Normal, Large or Very large (Settings → Appearance, per computer).
- **Dialogs** close with Esc or Ctrl+W; buttons highlighted with Tab can be operated with the keyboard.

### Skins

- **Skins:** Studio Teal, Light, Vintage Amp, Synthwave, Aluminium and **High contrast** (black, white, yellow) – a click selects, the interface changes colour immediately.
- **Accent colour:** as the skin, the Windows accent colour or your own colour – buttons, selection, logo and highlights are derived from it.
- **Switch automatically:** like Windows (light/dark) or by time of day; choose a light and a dark skin for it.
- **Decoration:** the motif at the top right – matching the skin (knobs, tubes, grid with sun, faders) or switched off. **Font:** default or another font.
- **Own skins:** "Create own skin …" opens the skin editor with live preview; right-clicking a skin uses it as a template. Own skins are stored as text files in the **Skins** folder of the project folder (applies to all computers, instructions in LIESMICH.txt) and can be edited there too.
- **Studio & logo:** studio name, subtitle, initials and your own logo for the sidebar, the manual cover and PDF reports. Without your own logo and without initials, the sidebar shows the DoeKlong icon; other initials appear as text. **PDF colours:** default (teal) or the skin's accent colour.

## Tips & shortcuts {#tips}

- **F1:** help for the current page in a separate window (stays open next to the program; Esc closes it).
- **Ctrl+K:** global search for devices, software, files, notes and commands.
- **Ctrl+N:** create something new on the current page – new device, new wish, new software, new module, add device …
- **F2:** edit the device (in the catalog and in the device details); **Del** deletes the selection in the catalog.
- **Icons:** the pencil edits, the bin deletes, ⋯ opens more actions – the same everywhere.
- **Ctrl+V** in the device details: paste an image from the clipboard.
- Drag **images from the browser** straight onto a device's image area.
- Date fields also accept short forms such as "04/2025" or "2025"; the calendar icon opens the date picker.
- You can enter prices with a comma or a dot.
