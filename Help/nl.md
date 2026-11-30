# FU Studio Inventar – Handleiding

FU Studio Inventar beheert je thuisstudio: apparaten, software, bestanden, bekabeling en waarden. Deze handleiding beschrijft alle onderdelen van het programma. In het programma opent **F1** de help in een apart venster bij het hoofdstuk van de pagina waarop je bent.

## Aan de slag {#start}

Het programma is één bestand (FUStudioInventar.exe) en hoeft niet geïnstalleerd te worden. Alle gegevens staan in de map **Data** naast de opslagmappen (Manuals, Rechnungen, Software, Firmware, Treiber, Presets, Samples, Localization). Staat deze projectmap in een gesynchroniseerde map zoals Synology Drive, dan werk je op meerdere computers met dezelfde gegevens.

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
- Wisselen tussen **lijst- en tegelweergave**. Rechts toont een voorbeeld het gekozen apparaat met „Details openen” en „Bewerken”.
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

Bovenaan staan de acties: **Bewerken, Online onderzoek, Fabrikantonderzoek, Kleinanzeigen, Verkopen, Afbeelding importeren, Exporteren als pdf**. De terug-link brengt je naar de pagina waar je vandaan kwam.

### Online onderzoek {#research}

Zoekt afbeeldingen, beschrijving en tweedehandsprijzen (Reverb) en Eurorack-gegevens (ModularGrid) – gratis. Met een eigen Claude-API-sleutel (instellingen) komen specificaties, nieuwprijzen, links en firmwareversies via zoeken op internet erbij. Je controleert elk voorstel voordat je het overneemt.

### Fabrikantonderzoek

Vindt de productpagina, handleidingen als pdf, downloads van software en firmware en YouTube-video's. Handleidingen worden direct in de map Manuals opgeslagen.

### Onderhoud en verzorging

Items zoals snaren vervangen, afstellen of schoonmaken met datum en kosten. Met een herinnering (in maanden) verschijnt het apparaat op tijd onder „Onderhoud nodig” in het overzicht.

## Verlanglijst {#wishlist}

Apparaten die je op het oog hebt – met streefprijs en link naar de verkoper.

- **Nieuwe wens** werkt zoals „Nieuw apparaat”, ook met overname uit een winkellink.
- **Winkel, Kleinanzeigen, Prijsvergelijking:** opent de productpagina, de zoekfunctie op kleinanzeigen.de of de zoekfunctie in je favoriete winkels.
- **Gekocht** zet de wens met één klik in de inventaris.

## Verkoop {#sale}

Apparaten met de status „te koop”.

- **Prijsvoorstel** op basis van de mediaan van tweedehandsprijzen op Reverb.
- **Advertentietekst** voor Kleinanzeigen: kies staat, inhoud, verzending en prijs – de tekst ontstaat automatisch en kan optioneel door AI worden herschreven. Hij verschijnt in de gekozen taal.
- **Verkocht:** opbrengst en datum invullen; het apparaat gaat naar de verkoopgeschiedenis.

## Eurorack {#eurorack}

Je behuizingen op ware breedte (bijv. 2 × 140 HP) met alle ingebouwde modules.

- Verplaats modules met **slepen en neerzetten** – binnen een behuizing, tussen behuizingen en naar het virtuele rack „Niet ingebouwd”.
- Een klik op een module opent de details.

## Studioplan {#studio}

De bekabeling van je studio:

- **Patchbay, mengpaneel, audio-interface en MIDI-router:** per aansluiting omschrijving, bron of bestemming, signaal en notitie.
- **MIDI-kanalen:** welk apparaat op welk kanaal ontvangt – dubbele toewijzingen worden gemarkeerd.
- **Waar hangt …?** vindt alle verbindingen van een apparaat.
- Elk plan kan **als pdf** worden geëxporteerd.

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

## Statistiek en pdf {#statistics}

- **Statistiek:** totale waarde, geschatte marktwaarde, waarde per categorie, apparaten per fabrikant.
- **Pdf-rapporten:** inventarislijst, verlanglijst, verzekeringslijst (met foto's, serienummers, dagwaarden en subtotalen) – met voorbeeld, direct als pdf opslaan of afdrukken.
- **CSV-export** van de inventaris voor Excel.

## Instellingen {#settings}

- **Weergave:** kies een skin (Studio Teal, Licht, Vintage Amp, Synthwave, Aluminium) – geldt voor deze computer.
- **Taal en „Datum en getallen”:** direct actief, zonder herstart (zie „Taal en vertalingen”).
- **AI-onderzoek:** eigen Claude-API-sleutel invoeren en testen; de sleutel wordt versleuteld opgeslagen.
- **Opslagmappen:** de locatie van de zeven mappen wijzigen.
- **Winkels:** eigen winkels met zoekadres toevoegen, favorieten kiezen en het ophalen van gegevens testen.
- **Gegevens en back-up:** gegevensmap kiezen, back-ups bekijken en terugzetten, het aantal te bewaren back-ups instellen, ‘Gegevenskwaliteit controleren …’.
- **Tweede back-updoel:** extra kopie op een externe schijf (zie ‘Gegevens, synchronisatie en back-up’).

## Gegevens, synchronisatie en back-up {#data}

- De database staat in **Data\inventar.db**. Met Synology Drive of iets vergelijkbaars werk je op meerdere computers met dezelfde gegevens – maar steeds op één computer tegelijk.
- Bij het afsluiten wordt een **back-up** gemaakt in Data\Backups (alleen na wijzigingen). Terugzetten gaat via de instellingen.
- Vóór grotere omzettingen maakt het programma daarnaast een eigen back-up.
- Herkent het programma conflictkopieën van de synchronisatie, dan waarschuwt het bij het starten.

### Tweede back-updoel

- Onder Instellingen → **Tweede back-updoel** kies je een map buiten de projectmap, bijv. op een externe schijf. Het doel geldt alleen voor deze computer.
- De database wordt daar bij het afsluiten geback-upt (huidige stand en 30 gedateerde versies). Afbeeldingen en opslagmappen worden ongeveer een minuut na de start op de achtergrond bijgewerkt; ‘Nu back-uppen’ start dit meteen.
- In het doel wordt **nooit iets verwijderd**. Verdwijnt een bestand uit de projectmap – bijv. door een synchronisatiefout –, dan blijft de kopie bewaard. Een gewijzigd bestand vervangt het oude pas nadat dat naar **_Ersetzt\datum** is verplaatst.
- De map **FUStudioInventar-Sicherung** heeft dezelfde opbouw als de projectmap en kan in noodgevallen direct als gegevensmap worden geopend (Instellingen → Gegevensmap wijzigen → de map Data daarin).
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
- **Eigen vertalingen:** in de map **Localization** (projectmap) vult een bestand zoals **nl.txt** de ingebouwde teksten aan of verbetert ze – één regel per tekst: Duitse tekst, tab, vertaling. Een nieuw bestand (bijv. **it.txt**) is een nieuwe taal. Teksten zonder vertaling noteert het programma in **fehlend-xx.txt**. „Vertalingen opnieuw laden” in de instellingen past wijzigingen toe zonder herstart. Details staan in LIESMICH.txt in dezelfde map.
- Ook deze handleiding is aan te passen: een bestand **help-xx.md** in de map Localization vervangt de ingebouwde hulp voor taal xx.

## Tips en sneltoetsen {#tips}

- **F1:** hulp bij de huidige pagina in een apart venster (blijft naast het programma open; Esc sluit het).
- **Ctrl+V** in de apparaatdetails: afbeelding uit het klembord plakken.
- Sleep **afbeeldingen uit de browser** direct op het afbeeldingsvlak van een apparaat.
- Datumvelden accepteren ook korte vormen zoals „04-2025” of „2025”; het kalendersymbool opent de datumkiezer.
- Prijzen kun je met een komma of een punt invoeren.
