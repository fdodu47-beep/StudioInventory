# StudioInventory – Handleiding

StudioInventory beheert je thuisstudio: apparaten, software, bestanden, bekabeling en waarden. Deze handleiding beschrijft alle onderdelen van het programma. In het programma opent **F1** de help in een apart venster bij het hoofdstuk van de pagina waarop je bent.

## Aan de slag {#start}

Er zijn twee manieren:

- **Installatieprogramma** (StudioInventory_Setup_vX.exe): de setup vraagt of het programma voor **alle gebruikers** (onder ‘Program Files’, met beheerdersrechten) of **alleen voor jou** (zonder beheerdersrechten) wordt geïnstalleerd en maakt een item in het Startmenu en desgewenst een snelkoppeling op het bureaublad. Een nieuwere setup werkt de bestaande installatie bij; via ‘Apps en onderdelen’ verwijder je haar. Daarbij vraagt het verwijderprogramma of ook de toepassingsgegevens in AppData (`%LOCALAPPDATA%\StudioInventory` met instellingen en cache, `%APPDATA%\StudioInventory` met de standaard-gegevensmap) moeten worden verwijderd – standaard blijven ze bewaard. Staat daar een inventaris, dan vraagt het nog een keer uitdrukkelijk. Een in de instellingen gekozen gegevensmap buiten AppData, bijv. de projectmap in Synology Drive, wordt nooit verwijderd. De setup installeert ook de map **Localization** (taal- en helpbestanden) in de programmamap en maakt de demogegevens aan in de toepassingsmap – alleen als daar nog geen gegevens staan en geen andere gegevensmap is gekozen; een update wijzigt bestaande gegevens nooit.
- **Eén bestand** (StudioInventory.exe): zonder installatie, bijv. direct starten vanuit een Synology Drive-map.

**Updates:** bij het starten vraagt het programma op de achtergrond bij GitHub naar een nieuwe versie. Is die er, dan toont het de wijzigingen; **Nu installeren** downloadt bij een installatie de nieuwe setup en werkt stil bij (in dezelfde modus, alle gebruikers of alleen jij); bij het losse programmabestand wordt de EXE na het afsluiten vervangen – daarna start het programma opnieuw. Vooraf wordt het gedownloade bestand vergeleken met de SHA-256-controlesom uit de release (SHA256SUMS.txt); klopt die niet, dan wordt niets geïnstalleerd. Is het programma digitaal ondertekend (uitgever ‘DoeKlong’), dan moet ook de update met hetzelfde certificaat ondertekend zijn. Zodat Windows DoeKlong als geverifieerde uitgever toont, start je `DoeKlong-Zertifikat-installieren.cmd` uit de programmamap eenmaal per computer via rechtsklik ‘Als administrator uitvoeren’. ‘Later’ vraagt het bij de volgende start opnieuw, ‘Deze versie overslaan’ pas bij de versie daarna. Onder Instellingen → **Updates** zet je de controle per computer uit en zoek je direct naar updates. De repository is openbaar, een toegangstoken is niet nodig.

Het programma slaat de gegevens per gebruiker op in diens AppData-map: **%APPDATA%\StudioInventory** met de map **Data** (database, afbeeldingen, back-ups) en daarnaast de opslagmappen (Manuals, Rechnungen, Software, Firmware, Treiber, Presets, Samples, Localization, Skins). In de instellingen kun je in plaats daarvan een andere gegevensmap kiezen – staat die in een gesynchroniseerde map zoals Synology Drive, dan werk je op meerdere computers met dezelfde gegevens.

- Links staat de navigatie, rechts de inhoud van de gekozen pagina.
- Bijna elke lijst kun je doorzoeken en filteren; een klik op een item opent de details.
- Wijzigingen worden direct opgeslagen. Bij het afsluiten maakt het programma automatisch een back-up.
- Is de inventaris op een andere computer geopend, dan verschijnt bij het starten een melding, zodat er geen wijzigingen worden overschreven.

## Overzicht {#overview}

De startpagina toont je studio in één oogopslag:

- **Kerncijfers:** apparaten, apparaatafbeeldingen, verlanglijst en Eurorack-modules. Een klik op „Apparaatafbeeldingen” opent de galerij.
- **Recent bewerkt:** de laatst gewijzigde apparaten.
- **Hoogtepunten van de verlanglijst, Eurorack-overzicht en gegevensstatus** (bijv. ontbrekende afbeeldingen of links). Een klik op de gegevensstatus opent ‘Gegevenskwaliteit controleren’.
- **Meldingsbalken** verschijnen bij nieuwe facturen, nieuwe bestanden in de opslagmappen, onderhoud dat nodig is, verlengingen van abonnementen en beschikbare firmware-updates – en als het tweede back-updoel al 14 dagen niet is geback-upt.

## Apparaten {#devices}

De apparatencatalogus bevat alle apparaten van je inventaris.

- **Zoeken** op fabrikant, model, categorie of inventarisnummer; **filteren** op categorie en status; **sorteren** bijv. op „Recent bewerkt”.
- Wisselen tussen **lijst- en tegelweergave**. Rechts toont een voorbeeld het gekozen apparaat met „Details openen” en „Alles bewerken … (F2)”.
- **Nieuw apparaat:** naam, fabrikant, categorie, status, prijs, aankoopdatum, garantie, serienummer en meer invullen.
- **Overnemen uit een webwinkel:** plak in „Nieuw apparaat” de link van een productpagina (bijv. Thomann, Music Store) en klik op „Gegevens ophalen” – naam, fabrikant, categorie, prijs, beschrijving, specificaties en productfoto worden overgenomen. Een gekopieerde link wordt automatisch herkend. „Zoeken bij …” opent de zoekfunctie van je favoriete winkels.
- **Status:** in inventaris, uitgeleend, in reparatie, te koop, verkocht of verlanglijst.
- Het **hartje** markeert favorieten.

### Afbeeldingengalerij {#images}

Alle apparaatafbeeldingen als tegels met zoeken en filters. Een klik op een tegel opent het apparaat.

## Apparaatdetails {#details}

De detailpagina bundelt alles over een apparaat:

- **Afbeeldingen:** importeren, vanuit de browser erin slepen of plakken met Ctrl+V; de eerste afbeelding is de hoofdafbeelding.
- **Overzicht en specificaties**, **notities** met opmaak (vet, cursief, lijsten; worden automatisch opgeslagen).
- **Aankoop en garantie:** serienummer, aankoopdatum, verkoper, prijs, garantie tot, aankoopbewijzen.
- **Documenten:** handleidingen, snelstartgidsen, facturen.
- **Firmware:** de ingevoerde firmwareversie met updatebestanden, changelogs en updateprogramma's. Is een updatebestand nieuwer dan de ingevoerde versie, dan verschijnt „Update beschikbaar”.
- **Software en drivers:** gekoppelde editors, drivers of soundsets. „Koppelen” kiest bestaande software of maakt nieuwe aan; één programma kan bij meerdere apparaten horen.
- **Sounds en presets:** SysEx-bestanden, presets en samplepacks met een notitie (bijv. „bas voor nummer X”).
- **Links, onderhoud en verzorging.**

**Direct in de kaart bewerken:** overzicht, technische gegevens, aankoop & garantie, firmwareversie en links hebben rechtsboven een **potlood**. Een klik maakt van de kaart een formulier; ‘Opslaan’ (of Enter) neemt over, ‘Annuleren’ (of Esc) verwerpt. Documenten, firmwarebestanden, software, sounds, onderhoud en notities bewerk je zoals voorheen direct in hun kaart. **Afbeeldingen** voeg je toe in de afbeeldingskaart: ‘+’ naast de miniaturen, Ctrl+V of naar de afbeelding slepen.

Bovenaan staan nog maar drie acties: **Onderzoek ▾** (online onderzoek, fabrikantonderzoek, Kleinanzeigen), **Uitlenen** of **Terugnemen** en **Verkopen**, en **Meer** met ‘Exporteren als pdf’, ‘Alles bewerken … (F2)’ – alle gegevens in één venster, ook aansluitingen, studioplan, rack & stroom – en ‘Apparaat verwijderen …’. De terug-link brengt je naar de pagina waar je vandaan kwam.

### Online onderzoek {#research}

Zoekt afbeeldingen, beschrijving en tweedehandsprijzen (Reverb) en Eurorack-gegevens (ModularGrid) – gratis. Je controleert elk voorstel voordat je het overneemt.

### Fabrikantonderzoek

Kant-en-klare zoekopdrachten in de browser voor de productpagina, handleidingen als pdf, downloads van software en firmware en YouTube-video's; de YouTube-zoekopdracht kun je als link bij het apparaat opslaan.

### Onderhoud en verzorging

Items zoals snaren vervangen, afstellen of schoonmaken met datum en kosten. Met een herinnering (in maanden) verschijnt het apparaat op tijd onder „Onderhoud nodig” in het overzicht.

### Uitlenen {#loans}

Wie heeft welk apparaat en sinds wanneer?

- **Uitlenen** (knop in de apparaatdetails): aan wie (bekende namen worden voorgesteld), optioneel contact, datum, **terug uiterlijk** en een notitie (bijv. accessoires). Het apparaat krijgt de status ‘Uitgeleend’.
- **Markering:** in de apparaatcatalogus staat ‘Uitgeleend aan …’, te late teruggaven zijn rood. De zoekfunctie van de catalogus vindt ook de naam. In het overzicht toont een melding alle uitgeleende apparaten (te late eerst); ‘Uitgeleende apparaten’ opent de catalogus met dit filter, net als de opdracht in de zoekfunctie (Ctrl+K).
- **Terugnemen:** datum en **retouropmerking** (bijv. ‘alles in orde’ of ‘kras op de behuizing’); de status van vóór het uitlenen wordt hersteld.
- **Geschiedenis:** de kaart ‘Uitlening’ in de apparaatdetails toont de huidige uitlening en alle eerdere met opmerking; elke regel is te bewerken.
- Wordt de status in de apparaateditor of via meervoudige selectie van ‘Uitgeleend’ gewijzigd, dan geldt de uitlening als teruggegeven.
- In de WebView kan ‘Uitlening (aan wie, sinds wanneer)’ worden ingeschakeld (eerst uit).

## Verlanglijst {#wishlist}

Apparaten die je op het oog hebt – met streefprijs en link naar de verkoper.

- **Nieuwe wens** werkt zoals „Nieuw apparaat”, ook met overname uit een winkellink.
- **Winkel, Kleinanzeigen, Prijsvergelijking:** opent de productpagina, de zoekfunctie op kleinanzeigen.de of de zoekfunctie in je favoriete winkels.
- **Gekocht** zet de wens met één klik in de inventaris.
- **Verwijderen** (prullenbak bij de wens) verwijdert na bevestiging een wens met afbeeldingen, notities en gevonden aanbiedingen; vooraf wordt de back-up ‘vor-loeschen’ gemaakt.

### Prijsalarm {#pricealert}

De app houdt de prijzen van je wensen in de gaten en meldt zich als er iets verandert.

- **Bronnen:** de winkellinks bij de wens (bijv. Thomann), de zoekfunctie in je **favoriete winkels met zoekadres** (Instellingen → Winkels; de app kiest het passende artikel uit de resultaten en onthoudt het) en **kleinanzeigen.de** (heel Duitsland, alleen aanbiedingen).
- **Alarm** als een aanbieding **op of onder de streefprijs** ligt (de prijs bij de wens), als een winkelprijs of advertentie **goedkoper is geworden** en bij elke **nieuwe Kleinanzeigen-advertentie** sinds de laatste controle. Bij de allereerste controle van een wens tellen alleen aanbiedingen onder de streefprijs.
- **Wanneer:** automatisch op de achtergrond bij het starten, hooguit eenmaal per dag, en altijd met **Prijzen controleren** op de verlanglijst.
- **Weergave:** op de verlanglijst staat bij elke wens de laagste winkelprijs en het aantal Kleinanzeigen-advertenties met de laagste prijs, plus een label bij nieuwe alarmen; bovenaan verschijnt ‘x nieuwe aanbiedingen’. Het overzicht toont een melding ‘Prijsalarm’.
- **Aanbiedingen** (knop bij de wens) toont alle gevonden aanbiedingen met prijs, vorige prijs, plaats, datum en ‘Verzending mogelijk’; ‘Openen’ toont de aanbieding in de browser, ‘Verbergen’ verbergt een ongeschikte advertentie blijvend. Daar stel je ook een **eigen zoekterm** en **uitsluitingswoorden** in, zet je het prijsalarm voor de wens uit en zie je het **prijsverloop** van de winkels. Bij het sluiten gelden de alarmen als gezien.
- **Weggefilterd** worden zoekertjes, defecte apparaten en knutselwaar (op woorden in de titel) en accessoires en lokaanbiedingen via de prijsgrens: advertenties onder 30 % van de streefprijs (instelbaar). Een ‘Hydrasynth met Decksaver’ blijft dus staan.
- **Instellingen → Prijsalarm:** automatische controle, Kleinanzeigen en winkelzoekfunctie aan/uit, grens voor accessoires, ‘Prijzen nu controleren’ en het logboek van de opvragingen (online.log).

### Wensen van de telefoon (Telegram) {#telegram}

Onderweg iets gezien? Stuur het naar je eigen Telegram-bot – de app haalt het op.

- **Instellen (eenmalig):** open in Telegram @BotFather, stuur /newbot, kies een naam en kopieer de toegangssleutel (token). Plak hem onder Instellingen → Wensen via Telegram en klik op ‘Opslaan en controleren’; dan ‘Verbinden’ en je bot /start sturen. De sleutel wordt versleuteld alleen op deze computer opgeslagen – op de tweede computer opnieuw invoeren.
- **Sturen:** een winkellink (bijv. via ‘Delen’ in de Thomann-app) of een apparaatnaam, eventueel met streefprijs: ‘Moog Labyrinth tot 650 €’. Een getal met € of EUR, of na ‘tot’, ‘max.’ of ‘bis’, geldt als prijs – modelnummers zoals ‘Behringer 2600’ blijven deel van de naam. /hilfe toont een korte uitleg.
- **Ophalen:** bij het starten en daarna elke 15 minuten zolang de app draait (uit te schakelen), of met ‘Nu ophalen’. De bot antwoordt met ‘📥 In de inbox van de verlanglijst: …’.
- **Overnemen:** op de verlanglijst verschijnt ‘x wensen van de telefoon’, in het overzicht een melding. ‘Overnemen’ opent ‘Nieuwe wens’ met naam, streefprijs en – bij een winkellink – de gegevens van de productpagina; ‘Verwerpen’ verwijdert de regel. Daarna geldt automatisch het prijsalarm.
- Alleen berichten uit de verbonden chat worden aangenomen. Telegram bewaart ongelezen berichten ongeveer 24 uur – was de app langer uit, dan gaan oudere berichten verloren.

### Android-app (telefoonkopie) {#android}

Je gegevens blijven lokaal in de Windows-app. Desgewenst zet die een **kopie voor de Android-app** in Google Drive.

- **Instellen (Windows):** ‘Google Drive voor Windows’ installeren en aanmelden. Onder **Instellingen → Android-app (telefoonkopie)** ‘Telefoonkopie op deze computer maken’ inschakelen en een map in Google Drive kiezen, bijv. ‘StudioInventory-Handy’ in ‘Mijn Drive’. De kopie wordt bij het afsluiten geschreven of met ‘Nu bijwerken’.
- **Inhoud:** dezelfde onderdelen en gegevens als de WebView (Instellingen → WebView). Licentiesleutels, inloggegevens, facturen en handleidingen komen nooit in de kopie.
- **Android-app installeren:** het bestand `StudioInventory_Android_v….apk` op de telefoon zetten en openen; Android vraagt eenmalig of apps uit deze bron geïnstalleerd mogen worden.
- **Eerste start:** ‘Handy-Kopie in Google Drive wählen’ en het bestand `StudioInventory-Handy.zip` aantikken. De app onthoudt het bestand, haalt bij het starten de nieuwste stand op en toont die ook offline. ‘Aktualisieren’ bovenaan laadt opnieuw.
- **Nieuwe wens op de telefoon:** ‘Neuer Wunsch …’ – naam, doelprijs, link, notitie – ‘Weiter’ en als opslaglocatie de map **vom-handy** naast de telefoonkopie kiezen. De Windows-app haalt de wens bij het starten en elke 5 minuten op in **Wensen van de telefoon** op de verlanglijst; daar neem je hem over of verwerp je hem.
- De eerste versie van de Android-app is alleen in het Duits.

## Verkoop {#sale}

Apparaten met de status „te koop”.

- **Prijsvoorstel** op basis van de mediaan van tweedehandsprijzen op Reverb.
- **Advertentietekst** voor Kleinanzeigen: kies staat, inhoud, verzending en prijs – de tekst ontstaat automatisch. Hij verschijnt in de gekozen taal.
- **Verkocht:** opbrengst en datum invullen; het apparaat gaat naar de verkoopgeschiedenis.

## Eurorack {#eurorack}

Je behuizingen op ware breedte (bijv. 2 × 140 HP) met alle ingebouwde modules.

- Verplaats modules met **slepen en neerzetten** – binnen een behuizing, tussen behuizingen en naar het virtuele rack „Niet ingebouwd”.
- Een klik op een module opent de details.

## Studioplan {#studio}

De bekabeling van je studio – audio, MIDI, USB en stroom:

- **Aansluitingen per apparaat:** in de apparaat-editor onder **Aansluitingen & studioplan** leg je de bussen van een apparaat aan – audio-uitgangen en -ingangen (met soort, bijv. Line mono), MIDI Out/Thru en In, USB (apparaataansluiting of poorten van een hub). Met ‘Stereopaar L/R’ of ‘meerdere …’ (doorlopend genummerd) gaat het snel. Per bus kies je **apparaat en aansluiting** aan de andere kant; ontbreekt daar een passende aansluiting, dan wordt die aangelegd. Een kabel wordt maar één keer opgeslagen en verschijnt bij beide apparaten.
- **In studioplan tonen:** per apparaat aan of uit. Eurorack-modules, software en toebehoren zijn standaard verborgen; zet het aan om een module aansluitingen te geven.
- **Functie:** normaal apparaat, **patchbay, mengpaneel, audio-interface, MIDI-router of USB-hub**. Deze apparaten krijgen genummerde aansluitingen (aantal in de editor of via ‘Aantal wijzigen’) en een eigen tabblad in het studioplan. Een **patchbay** heeft punten met **boven een ingang** (bron) en **onder een uitgang** (bestemming) – 48 bussen per kant zijn 24 punten.
- **Tabblad per apparaat:** overzicht als frontaanzicht – bij de patchbay twee rijen ‘Boven · ingangen’ en ‘Onder · uitgangen’ met apparaat en aansluiting, bij het mengpaneel de kanalen met bron en herkomst (bijv. ‘← PX3000 · Punt 1 ← Protein · Out 1’). Daaronder de bezetting om te bewerken; wijzigingen worden direct opgeslagen.
- **Volledig signaalpad:** over patchbays heen tonen editor, studioplan en ‘Waar hangt …?’ de hele weg, bijv. ‘Out 1 → PX3000 · Punt 1 → RX1202FX · K1’. Punten in de modus ‘Gescheiden’ onderbreken het.
- **Racks & stroom:** leg 19"-racks aan met hun aantal hoogte-eenheden (HE) en stekkerdozen (eventueel met een eigen HE in het rack). De positie van een stekkerdoos kies je bij het aanleggen of bewerken vrij uit de lijst met HE (vrije en bezette zijn gemarkeerd, bezette kun je niet kiezen) of ‘geen HE’ voor montage achter of aan de zijkant. Een klik op een vrije HE plaatst een apparaat, legt daar een nieuwe stekkerdoos aan of zet een bestaande stekkerdoos daarheen; een klik op een stopcontact steekt een apparaat in; rechtsklik haalt het eruit of trekt de stekker eruit. In de apparaat-editor onder **Rack & stroom** kies je rack, bovenste HE, hoogte, stekkerdoos en stopcontact direct. ‘Nog open’ toont rackapparaten zonder plek en apparaten zonder stopcontact.
- **MIDI-kanalen:** welk apparaat op welk kanaal ontvangt – dubbele toewijzingen worden gemarkeerd.
- **Waar hangt …?** toont alle aansluitingen van een apparaat met de tegenkant en het pad; daaronder de nog niet bekabelde apparaten.
- Elk tabblad kan **als pdf** worden geëxporteerd (patchbay met frontaanzicht, racks & stroom met HE- en stopcontactbezetting).
- Bij de eerste start van 1.30.0 wordt de bestaande bezetting overgenomen; ontbrekende aansluitnummers worden afgeleid uit punt of kanaal.

## Kabels {#cables}

De kabelvoorraad als **aantallen per kabeltype** en de vergelijking met het studioplan:

- **Voorraad:** met ‘Kabeltype toevoegen’ leg je bijv. ‘jack 6,3 mono – jack 6,3 mono, 1 m, 12 stuks’ aan – met stekker A en B, lengte, aantal, kleur, opslagplaats en notitie. Het aantal wijzig je direct met − en +. ‘in studioplan’ toont hoeveel er gebruikt worden, ‘vrij’ de rest.
- **Bussen:** zodat het programma weet welke kabel een verbinding nodig heeft, voer je in de apparaat-editor onder ‘Aansluitingen & studioplan’ bij elke audio-aansluiting de **bus** in (jack 6,3 mono/TRS, XLR, XLR/jack-combo, mini-jack, cinch …). Bij patchbay, mengpaneel, interface, MIDI-router en USB-hub geldt de keuze ‘Bussen’ voor alle genummerde aansluitingen tegelijk. Bij MIDI en USB is de bus al de keuze ‘Bus’.
- **Wat heb ik nodig?** Voor elke verbinding in het studioplan zoekt het programma een passend, vrij kabeltype in de voorraad (een combobus past bij XLR en jack). Wat ontbreekt, staat per stekkerpaar samengevat – per klik afzonderlijk of allemaal **op de verlanglijst**. Verbindingen zonder bus worden met de betreffende apparaten vermeld.
- **Kabels in het studioplan:** elke verbinding met stekkers, kabel en status (aanwezig, toegewezen, ontbreekt, bus ontbreekt). In plaats van ‘automatisch’ kun je een kabeltype vast toewijzen, bijv. de kabel van 5 m voor de lange weg. Alleen kabeltypes waarvan de stekkers bij de bussen passen, staan in de keuze; ontbreekt de bus, dan is de keuze vergrendeld. ‘alleen open’ toont alleen wat nog ontbreekt.
- **Netsnoeren:** in de apparaat-editor onder ‘Rack & stroom’ kies je het netsnoer van een apparaat uit de voorraad (stekkervoedingen: ‘geen netsnoer’); het telt dan ook mee.
- **Pdf / Afdrukken:** voorraad, tekortlijst en kabels in het studioplan.

## Software {#software}

Alles wat op je computers draait: DAW, plug-ins, samplebibliotheken, editors, drivers en hulpprogramma's.

- **Licentie:** soort, licentiebeheer (iLok, Native Access …), account (e-mail), licentiesleutel (verborgen; tonen/kopiëren), activeringen, overdraagbaarheid. Wachtwoorden worden bewust niet opgeslagen.
- **Abonnementen:** verlenging, kosten per jaar en opzegtermijn – melding 60 dagen van tevoren.
- **Installatie:** op welke computer (de huidige is gemarkeerd), pad, grootte, downloadpagina, systeemvereisten.
- **Installatiebestanden:** zoveel installatiebestanden per software als nodig, bijv. voor Windows en macOS. Het platform wordt aan de extensie herkend (.exe/.msi → Windows, .dmg/.pkg → macOS, .deb/.AppImage → Linux; bij .zip aan de bestandsnaam) en kan in de lijst worden gewijzigd. De checklist herinstallatie toont per computer het passende installatiebestand.
- **Apparaten:** één programma kan bij meerdere apparaten horen (bijv. één driver voor twee apparaten).
- **Checklist herinstallatie:** pdf per computer – eerst licentiebeheer en accounts, daarna elk programma om af te vinken.

## Bestanden {#files}

De pagina „Bestanden” toont alle bestanden van je studio in vier tabbladen:

- **Documenten:** handleidingen, snelstartgidsen, facturen en aankoopbewijzen.
- **Firmware:** firmware-items van alle apparaten met hun bestanden; de rol van een bestand (update, changelog, instructies, updateprogramma) wijzig je via het menu.
- **Software en drivers:** alle software met de installatiebestanden (per platform) en apparaten.
- **Sounds en presets:** SysEx-bestanden, presets en samplepacks met notities.

Elke regel heeft een menu (⋯) met Openen, Weergeven in Verkenner en Verwijderen; „Map openen” springt naar de bijbehorende opslagmap.

### Opslagmappen en scan bij het starten

Bestanden staan in mappen naast de gegevensmap: **Rechnungen (facturen), Manuals, Software, Firmware, Treiber (drivers), Presets, Samples** (submappen toegestaan); de database bewaart alleen verwijzingen. Bij het starten herkent het programma nieuwe bestanden en wijst ze automatisch toe aan het juiste apparaat of de juiste software – afhankelijk van de map als document, firmwarebestand, driver of sound. Onduidelijke gevallen verschijnen in het venster „Nieuwe bestanden toewijzen”. Nieuwe pdf-facturen (Thomann, Amazon, Gear4music e.a.) worden gelezen; aankoopdatum, verkoper, prijs en garantie worden overgenomen.

## Statistiek {#statistics}

- **Statistiek:** totale waarde, geschatte marktwaarde, waarde per categorie, apparaten per fabrikant en status – met **Pdf / Afdrukken** als rapport.
- **Pdf / Afdrukken op elke overzichtspagina:** apparaten (de getoonde lijst met filter en sortering; plus de **verzekeringslijst** met foto's, serienummers, dagwaarden en subtotalen), verlanglijst, verkoop (te koop en verkocht met opbrengst), Eurorack (rijen, HP-positie en bezetting per behuizing), studioplan, software (getoonde lijst per type, zonder licentiesleutels), bestanden (lijst van het huidige tabblad) en statistiek. Elk rapport opent een voorbeeld met ‘Als pdf opslaan’ en ‘Afdrukken’.
- **CSV-export** van de inventaris voor Excel, database back-uppen en de gegevensmap openen onder ‘Export en back-up’.

## Instellingen {#settings}

Bovenaan staan links naar alle onderdelen; bij het scrollen blijft een balk met dezelfde links en ‘Naar boven’ zichtbaar.

- **Weergave:** kies een skin (Studio Teal, Licht, Vintage Amp, Synthwave, Aluminium) – geldt voor deze computer.
- **Taal en „Datum en getallen”:** direct actief, zonder herstart (zie „Taal en vertalingen”).
- **Opslagmappen:** de locatie van de zeven mappen wijzigen.
- **Winkels:** eigen winkels met zoekadres toevoegen, favorieten kiezen en het ophalen van gegevens testen.
- **Gegevens en back-up:** gegevensmap kiezen (staan er in de nieuwe map al gegevens, dan vraagt het programma of het die moet **gebruiken** of met de huidige inventaris **overschrijven** – vóór het overschrijven wordt de bestaande database bewaard in de submap Backups van de doelmap), **Gegevensmap verplaatsen** (gegevensmap en opslagmappen met alle inhoud naar een willekeurige plek verhuizen; dit gebeurt bij het herstarten, bestaande bestanden op de bestemming worden nooit overschreven), back-ups bekijken en terugzetten, het aantal te bewaren back-ups instellen, ‘Gegevenskwaliteit controleren …’.
- **Opslagmappen:** wijst een opslagmap nog naar een oude of niet meer bestaande locatie (bijv. na het verplaatsen van de projectmap), dan zet het programma haar bij het starten terug op de standaard; bewust gekozen, bestaande mappen blijven.
- **Tweede back-updoel:** extra kopie op een externe schijf (zie ‘Gegevens, synchronisatie en back-up’).
- **Prijsalarm:** automatische controle, bronnen en grens voor accessoires (zie ‘Prijsalarm’ onder Verlanglijst).
- **Wensen via Telegram:** je eigen bot verbinden (zie ‘Wensen van de telefoon’ onder Verlanglijst).
- **WebView (telefoonweergave):** een webpagina van de inventaris voor je telefoon maken en kiezen wat erop staat (zie ‘WebView’).
- **Over:** versienummer en herkomst van de online gegevens; StudioInventory is een programma van **DoeKlong** (logo bovenaan de kaart).

## WebView (telefoonweergave) {#webview}

De WebView is een **alleen-lezen webpagina** van je inventaris voor de telefoon – bijv. in de winkel: ‘Heb ik dit al?’.

- **Locatie:** de app schrijft de pagina in de uitvoermap – standaard de map **WebView** in de projectmap (naast **Data**), vrij te kiezen onder Instellingen → WebView met ‘Map wijzigen …’: `index.html`, `data.js` met de gegevens, voorbeeldafbeeldingen in de map `img` en de bestanden om haar als app te installeren (`manifest.webmanifest`, `sw.js`, `icon.png`). De map neem je zelf op in je webserver, bijv. in de Web Station van de Synology.
- **Bijwerken:** automatisch bij het afsluiten van de app (uit te schakelen) of onder Instellingen → WebView met ‘Nu bijwerken’; ook via de zoekfunctie (Ctrl+K) ‘WebView bijwerken’. ‘In browser openen’ toont de pagina direct vanaf de pc.
- **Wat er getoond wordt, stel je in bij de instellingen:**
  - **Onderdelen:** verlanglijst, verkochte apparaten, software, kabels, racks en stroom. ‘Apparaten’ is altijd aanwezig.
  - **Gegevens van de apparaten:** afbeeldingen, inventarisnummer, beschrijving, technische gegevens, locatie, stroomaansluiting, aansluitingen uit het studioplan, links, serienummer, aankoopdatum en verkoper, garantie, aankoop- of wensprijs, marktwaarde, vraagprijs en notities. Naam, fabrikant, categorie en status zijn altijd aanwezig.
  - **Titel van de pagina**, bijv. de naam van je studio.
- **Nooit geëxporteerd:** licentiesleutels, account-e-mails, inloggegevens en bestanden (facturen, handleidingen). Prijzen en serienummers staan eerst uit – zet ze alleen aan als de pagina niet vrij via internet bereikbaar is (bijv. alleen thuisnetwerk, via VPN of met wachtwoordbeveiliging van de webserver).
- **Op de telefoon:** zoekveld bovenaan (‘Heb ik dit al?’) met een melding of het apparaat al in de inventaris of op de verlanglijst staat; filter op categorie; tikken opent de detailpagina. Onderaan de tabbladen Apparaten, Verlanglijst, Software, Kabels en Racks. De pagina volgt de lichte/donkere modus van de telefoon en verschijnt in de taal van de app.
- **Als app op het beginscherm:** via ‘Toevoegen aan beginscherm’ in de browser. Wordt de pagina via https aangeboden, dan onthoudt ze de laatste stand en werkt ze ook zonder verbinding.

## Gegevens, synchronisatie en back-up {#data}

- De database staat in **Data\inventar.db**. Met Synology Drive of iets vergelijkbaars werk je op meerdere computers met dezelfde gegevens – maar steeds op één computer tegelijk.
- Bij het afsluiten wordt een **back-up** gemaakt in Data\Backups (alleen na wijzigingen). Terugzetten gaat via de instellingen.
- Vóór grotere omzettingen maakt het programma daarnaast een eigen back-up.
- Herkent het programma conflictkopieën van de synchronisatie, dan waarschuwt het bij het starten.
- **Projectmap verplaatsen:** de hele projectmap (met Data, Rechnungen, Manuals …) kun je altijd verplaatsen of hernoemen – alle verwijzingen zijn relatief opgeslagen. Bij de volgende start zoekt het programma hem in de buurt van de oude plek; vindt het hem niet, dan kies je hem opnieuw met ‘Map kiezen …’.

### Tweede back-updoel

- Onder Instellingen → **Tweede back-updoel** kies je een map buiten de projectmap, bijv. op een externe schijf. Het doel geldt alleen voor deze computer.
- De database wordt daar bij het afsluiten geback-upt (huidige stand en 30 gedateerde versies). Afbeeldingen en opslagmappen worden ongeveer een minuut na de start op de achtergrond bijgewerkt; ‘Nu back-uppen’ start dit meteen.
- In het doel wordt **nooit iets verwijderd**. Verdwijnt een bestand uit de projectmap – bijv. door een synchronisatiefout –, dan blijft de kopie bewaard. Een gewijzigd bestand vervangt het oude pas nadat dat naar **_Ersetzt\datum** is verplaatst.
- De map **StudioInventory-Sicherung** heeft dezelfde opbouw als de projectmap en kan in noodgevallen direct als gegevensmap worden geopend (Instellingen → Gegevensmap wijzigen → de map Data daarin).
- Is de schijf niet aangesloten, dan wordt de back-up overgeslagen; na 14 dagen zonder back-up verschijnt een melding in het overzicht.

### Gegevenskwaliteit controleren

- Bereikbaar via het overzicht (gegevensstatus) en de instellingen. Het rapport toont: apparaten zonder serienummer, zonder aankoopbewijs, zonder aankoopprijs of -datum, zonder afbeelding, verwijzingen naar ontbrekende bestanden en mogelijke dubbele items (zelfde serienummer of zelfde fabrikant en naam).
- De knoppen bovenaan filteren per controle. **Openen** toont het apparaat in het hoofdvenster; het venster blijft open en wordt bijgewerkt als je terugkeert.
- **Verbergen** verbergt een melding blijvend – bijv. voor kabels zonder serienummer of meerdere gelijke Eurorack-modules. ‘Verborgen meldingen tonen’ haalt ze terug.
- **Als pdf** maakt het rapport van de openstaande meldingen.

## Taal en vertalingen {#language}

- **Taal:** Duits, Engels, Frans of Nederlands – wisselen in de instellingen, direct actief.
- **Datum en getallen:** notatie voor datums, getallen en prijzen (bijv. Nederland 15-04-2025 · € 1.299,00) of automatisch passend bij de taal.
- Opgeslagen waarden zoals categorieën en statussen zijn taalneutraal en worden in de gekozen taal getoond.
- **Eigen vertalingen:** Met de setup geïnstalleerd staan de taal- en helpbestanden in de map **Localization** in de programmamap; bestanden in de map Localization van de projectmap (gebruikersmap) hebben voorrang – daar volstaan je eigen wijzigingen. Zonder installatie (losse EXE) geldt alleen de projectmap. de map **Localization** (projectmap) bevat alle taalbestanden (**de.txt, en.txt, fr.txt, nl.txt**) en de help (**help-xx.md**) volledig – je kunt ze direct bewerken. Eén regel per tekst: Duitse tekst, tab, vertaling. Een nieuw bestand (bijv. **it.txt**) is een nieuwe taal. Teksten zonder vertaling noteert het programma in **fehlend-xx.txt**. ‘Vertalingen opnieuw laden’ in de instellingen past wijzigingen toe zonder herstart.
- **Je wijzigingen blijven behouden:** bij elke start vergelijkt het programma de bestanden met zijn eigen versie (submap **_original**). Items die je hebt gewijzigd blijven, nieuwe programmateksten komen erbij, eigen extra items staan aan het einde. Een bewerkt helpbestand blijft ook; de nieuwe programmaversie staat dan ernaast als **help-xx.neu.md**. Terug naar de programmaversie: regel of bestand verwijderen. Details staan in LIESMICH.txt in dezelfde map.

## Interface en skins {#appearance}

- **Zijbalk:** ingedeeld in Inventaris, Studio, Software en bestanden en Systeem. De pijl bovenaan klapt hem in tot pictogrammen (geldt voor deze computer).
- **Zoeken (Ctrl+K):** het zoekveld in de titelbalk vindt apparaten, software, bestanden (handleidingen, firmware, sounds, installatiebestanden), notities en opdrachten zoals ‘Nieuw apparaat’ of ‘Nu back-uppen’. Pijltoetsen kiezen, Enter opent, Shift+Enter toont een bestand in Verkenner.
- **Apparatencatalogus:** in de lijstweergave sorteren de kolomkoppen (nogmaals klikken keert de volgorde om). Met Ctrl/Shift+klik of Ctrl+A selecteer je meerdere apparaten en wijzig je status of categorie, stel je favorieten in, maak je een pdf of verwijder je ze (eerst wordt een back-up gemaakt). Toetsenbord: Enter opent, F2 bewerkt, Del verwijdert.
- **Apparaatdetails:** bij het scrollen verschijnt bovenaan een sprongbalk naar afbeeldingen, notities, gegevens, documenten, firmware, software, sounds en onderhoud.
- **Overzicht:** alle meldingen (facturen, nieuwe bestanden, onderhoud, abonnementen, back-up) staan in één kaart die je kunt inklappen.
- **Korte meldingen** rechtsonder bevestigen acties zoals ‘Back-up gemaakt’ en verdwijnen vanzelf; een klik sluit ze.
- **Weergavegrootte:** Compact, Normaal, Groot of Zeer groot (Instellingen → Weergave, per computer).
- **Dialoogvensters** sluiten met Esc of Ctrl+W; met Tab gemarkeerde knoppen zijn met het toetsenbord te bedienen.

### Skins

- **Skins:** Studio Teal, Licht, Vintage Amp, Synthwave, Aluminium en **Hoog contrast** (zwart, wit, geel) – een klik kiest, de interface verandert direct van kleur.
- **Accentkleur:** zoals de skin, de Windows-accentkleur of een eigen kleur – knoppen, selectie, logo en markeringen worden ervan afgeleid.
- **Automatisch wisselen:** zoals Windows (licht/donker) of op tijd; kies daarvoor een lichte en een donkere skin.
- **Decoratie:** het motief rechtsboven – passend bij de skin (knoppen, buizen, raster met zon, faders) of uit. **Lettertype:** standaard of een ander lettertype.
- **Eigen skins:** ‘Eigen skin maken …’ opent de skin-editor met live voorbeeld; rechtsklikken op een skin gebruikt hem als sjabloon. Eigen skins staan als tekstbestand in de map **Skins** in de projectmap (geldt op alle computers, handleiding in LIESMICH.txt) en kunnen daar ook worden bewerkt.
- **Studio en logo:** studionaam, ondertitel, afkorting en een eigen logo voor de zijbalk, het voorblad van de handleiding en pdf-rapporten. Zonder eigen logo en zonder afkorting toont de zijbalk het DoeKlong-symbool; een andere afkorting verschijnt als tekst. **Pdf-kleuren:** standaard (teal) of de accentkleur van de skin.

## Tips en sneltoetsen {#tips}

- **F1:** hulp bij de huidige pagina in een apart venster (blijft naast het programma open; Esc sluit het).
- **Ctrl+K:** globaal zoeken naar apparaten, software, bestanden, notities en opdrachten.
- **Ctrl+N:** iets nieuws aanmaken op de huidige pagina – nieuw apparaat, nieuwe wens, nieuwe software, nieuwe module, apparaat toevoegen …
- **F2:** apparaat bewerken (in de catalogus en de apparaatdetails); **Del** verwijdert in de catalogus de selectie.
- **Symbolen:** het potlood bewerkt, de prullenbak verwijdert, ⋯ opent meer acties – overal hetzelfde.
- **Ctrl+V** in de apparaatdetails: afbeelding uit het klembord plakken.
- Sleep **afbeeldingen uit de browser** direct op het afbeeldingsvlak van een apparaat.
- Datumvelden accepteren ook korte vormen zoals „04-2025” of „2025”; het kalendersymbool opent de datumkiezer.
- Prijzen kun je met een komma of een punt invoeren.
