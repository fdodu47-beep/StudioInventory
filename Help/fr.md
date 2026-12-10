# StudioInventory – Manuel d'utilisation

StudioInventory gère ton home studio : appareils, logiciels, fichiers, câblage et valeurs. Ce manuel décrit toutes les parties du programme. Dans le programme, **F1** ouvre l'aide dans une fenêtre séparée, à la section correspondant à la page affichée.

## Premiers pas {#start}

Il y a deux possibilités :

- **Installateur** (StudioInventory_Setup_vX.exe) : l'installation demande si le programme doit être installé pour **tous les utilisateurs** (dans « Programmes », avec droits d'administrateur) ou **seulement pour toi** (sans droits d'administrateur) et crée une entrée dans le menu Démarrer et, si tu le souhaites, un raccourci sur le bureau. Une nouvelle version de l'installateur met à jour l'installation existante ; « Applications et fonctionnalités » la désinstalle. La désinstallation demande s'il faut aussi supprimer les données d'application dans AppData (`%LOCALAPPDATA%\StudioInventory` avec les paramètres et le cache, `%APPDATA%\StudioInventory` avec le dossier de données par défaut) – par défaut, elles sont conservées. Si un inventaire s'y trouve, elle redemande explicitement. Un dossier de données choisi dans les paramètres en dehors d'AppData, p. ex. le dossier de projet dans Synology Drive, n'est jamais supprimé. L'installateur installe aussi le dossier **Localization** (fichiers de langue et d'aide) dans le dossier du programme et crée les données de démonstration dans le dossier de l'application – seulement s'il n'y a encore aucune donnée et aucun autre dossier de données choisi ; une mise à jour ne modifie jamais les données existantes.
- **Fichier unique** (StudioInventory.exe) : sans installation, p. ex. à lancer directement depuis un dossier Synology Drive.

**Mises à jour :** au démarrage, le programme demande en arrière-plan à GitHub s'il existe une nouvelle version. Si oui, il affiche les changements ; **Installer maintenant** télécharge le nouvel installateur pour une installation et met à jour en silence (dans le même mode, tous les utilisateurs ou seulement toi) ; pour le fichier unique, l'EXE est remplacé après la fermeture – ensuite le programme redémarre. Auparavant, le fichier téléchargé est comparé à la somme de contrôle SHA-256 de la version (SHA256SUMS.txt) ; si elle ne correspond pas, rien n'est installé. Si le programme est signé numériquement (éditeur « DoeKlong »), la mise à jour doit être signée avec le même certificat. Pour que Windows affiche DoeKlong comme éditeur vérifié, lancer une fois par ordinateur `DoeKlong-Zertifikat-installieren.cmd` du dossier du programme avec clic droit « Exécuter en tant qu'administrateur ». « Plus tard » redemande au prochain démarrage, « Ignorer cette version » seulement pour la version suivante. Sous Paramètres → **Mises à jour**, tu désactives la vérification par ordinateur et cherches tout de suite des mises à jour. Le dépôt est public, aucun jeton d'accès n'est nécessaire.

Le programme enregistre les données de chaque utilisateur dans son dossier AppData : **%APPDATA%\StudioInventory** avec le dossier **Data** (base de données, images, sauvegardes) et, à côté, les dossiers de rangement (Manuals, Rechnungen, Software, Firmware, Treiber, Presets, Samples, Localization, Skins). Dans les paramètres, tu peux choisir un autre dossier de données – s'il se trouve dans un dossier synchronisé comme Synology Drive, tu travailles avec les mêmes données sur plusieurs ordinateurs.

- La navigation se trouve à gauche, le contenu de la page choisie à droite.
- Presque toutes les listes peuvent être recherchées et filtrées ; un clic sur une entrée ouvre ses détails.
- Les modifications sont enregistrées immédiatement. À la fermeture, le programme crée automatiquement une sauvegarde.
- Si l'inventaire est ouvert sur un autre ordinateur, un avertissement s'affiche au démarrage afin qu'aucune modification ne soit écrasée.

## Vue d'ensemble {#overview}

La page d'accueil montre ton studio d'un coup d'œil :

- **Chiffres clés :** appareils, images, liste d'envies et modules Eurorack. Un clic sur « Images des appareils » ouvre la galerie.
- **Modifiés récemment :** les derniers appareils modifiés.
- **Points forts de la liste d'envies, aperçu Eurorack et état des données** (p. ex. images ou liens manquants). Un clic sur l'état des données ouvre « Vérifier la qualité des données ».
- **Bandeaux d'information** pour les nouvelles factures, les nouveaux fichiers, l'entretien à faire, les renouvellements d'abonnement et les mises à jour de firmware disponibles – et quand la deuxième destination de sauvegarde n'a pas été sauvegardée depuis 14 jours.

## Appareils {#devices}

Le catalogue contient tous les appareils de ton inventaire.

- **Recherche** par fabricant, modèle, catégorie ou n° d'inventaire ; **filtres** par catégorie et statut ; **tri** p. ex. par « Modifié récemment ».
- Basculer entre **liste et vignettes**. À droite, un aperçu montre l'appareil choisi avec « Ouvrir les détails » et « Tout modifier … (F2) ».
- **Nouvel appareil :** nom, fabricant, catégorie, statut, prix, date d'achat, garantie, numéro de série, etc.
- **Reprendre depuis une boutique :** dans « Nouvel appareil », colle le lien d'une page produit (p. ex. Thomann, Music Store) et clique sur « Récupérer les données » – nom, fabricant, catégorie, prix, description, caractéristiques et photo sont repris. Un lien copié est reconnu automatiquement. « Rechercher chez … » ouvre la recherche de tes boutiques favorites.
- **Statut :** en inventaire, prêté, en réparation, à vendre, vendu ou liste d'envies.
- Le **cœur** marque les favoris.

### Galerie d'images {#images}

Toutes les images des appareils en vignettes, avec recherche et filtres. Un clic sur une vignette ouvre l'appareil.

## Détails de l'appareil {#details}

La page de détails réunit tout ce qui concerne un appareil :

- **Images :** importer, glisser depuis le navigateur ou coller avec Ctrl+V ; la première image est l'image principale.
- **Aperçu et caractéristiques**, **notes** avec mise en forme (gras, italique, listes ; enregistrées automatiquement).
- **Achat et garantie :** numéro de série, date d'achat, revendeur, prix, garantie jusqu'au, justificatifs.
- **Documents :** manuels, guides de démarrage, factures.
- **Firmware :** version saisie avec fichiers de mise à jour, journaux des modifications et programmes de mise à jour. Si un fichier de mise à jour est plus récent que la version saisie, « Mise à jour disponible » s'affiche.
- **Logiciels et pilotes :** éditeurs, pilotes ou banques de sons liés. « Lier » choisit un logiciel existant ou en crée un nouveau ; un logiciel peut appartenir à plusieurs appareils.
- **Sons et presets :** fichiers SysEx, presets et packs d'échantillons avec une note (p. ex. « basse pour le morceau X »).
- **Liens, entretien et soin.**

**Modifier directement dans la carte :** aperçu, caractéristiques techniques, achat & garantie, version du firmware et liens ont un **crayon** en haut à droite. Un clic transforme la carte en formulaire ; « Enregistrer » (ou Entrée) valide, « Annuler » (ou Échap) abandonne. Documents, fichiers firmware, logiciels, sons, entretien et notes se modifient comme avant directement dans leur carte. Les **images** s'ajoutent dans la carte d'images : « + » à côté des miniatures, Ctrl+V ou glisser sur l'image.

En haut, il ne reste que trois actions : **Recherche ▾** (recherche en ligne, recherche fabricant, Kleinanzeigen), **Prêter** ou **Reprendre** et **Vendre**, ainsi que **Plus** avec « Exporter en PDF », « Tout modifier … (F2) » – toutes les données dans une fenêtre, y compris connexions, plan du studio, rack & alimentation – et « Supprimer l'appareil … ». Le lien retour ramène à la page d'origine.

### Recherche en ligne {#research}

Trouve images, description et prix d'occasion (Reverb) ainsi que les données Eurorack (ModularGrid) – gratuitement. Tu vérifies chaque proposition avant de l'appliquer.

### Recherche fabricant

Recherches toutes prêtes dans le navigateur pour la page produit, les manuels PDF, les téléchargements de logiciels et de firmware ainsi que des vidéos YouTube ; la recherche YouTube peut être enregistrée comme lien sur l'appareil.

### Entretien et soin

Entrées comme changement de cordes, réglage ou nettoyage avec date et coût. Avec un rappel (en mois), l'appareil apparaît à temps sous « Entretien à faire » dans la vue d'ensemble.

### Prêts {#loans}

Qui a quel appareil et depuis quand ?

- **Prêter** (bouton dans les détails de l'appareil) : à qui (les noms connus sont proposés), contact facultatif, date, **retour avant le** et une note (p. ex. accessoires). L'appareil prend le statut « Prêté ».
- **Marquage :** le catalogue indique « Prêté à … », les retours en retard sont en rouge. La recherche du catalogue trouve aussi le nom. Dans l'aperçu, une indication liste tous les appareils prêtés (en retard d'abord) ; « Appareils prêtés » ouvre le catalogue avec ce filtre, tout comme la commande de la recherche (Ctrl+K).
- **Reprendre :** date et **note de retour** (p. ex. « tout va bien » ou « rayure sur le boîtier ») ; le statut d'avant le prêt est rétabli.
- **Historique :** la carte « Prêt » des détails de l'appareil montre le prêt en cours et tous les précédents avec leur note ; chaque entrée est modifiable.
- Si le statut passe de « Prêté » à un autre dans l'éditeur ou via la sélection multiple, le prêt est considéré comme rendu.
- Dans la WebView, « Prêt (à qui, depuis quand) » peut être activé (désactivé au départ).

## Liste d'envies {#wishlist}

Les appareils que tu as en vue – avec prix cible et lien vers le revendeur.

- **Nouvelle envie** fonctionne comme « Nouvel appareil », y compris la reprise depuis un lien de boutique.
- **Boutique, Kleinanzeigen, Comparer les prix :** ouvre la page produit, la recherche sur kleinanzeigen.de ou la recherche dans tes boutiques favorites.
- **Acheté** transfère l'envie dans l'inventaire en un clic.
- **Supprimer** (corbeille de l'envie) supprime une envie après confirmation, avec images, notes et offres trouvées ; la sauvegarde « vor-loeschen » est créée auparavant.

### Alerte de prix {#pricealert}

L'application surveille les prix de tes envies et te prévient quand quelque chose bouge.

- **Sources :** les liens de boutique de l'envie (p. ex. Thomann), la recherche dans tes **boutiques favorites avec adresse de recherche** (Paramètres → Boutiques ; l'application choisit l'article correspondant dans les résultats et le mémorise) et **kleinanzeigen.de** (toute l'Allemagne, offres uniquement).
- **Alerte** quand une offre est **inférieure ou égale au prix cible** (le prix de l'envie), quand un prix en boutique ou une annonce est **devenu moins cher** et pour chaque **nouvelle annonce Kleinanzeigen** depuis la dernière vérification. Lors de la toute première vérification d'une envie, seules les offres sous le prix cible comptent.
- **Quand :** automatiquement en arrière-plan au démarrage, au plus une fois par jour, et à tout moment avec **Vérifier les prix** sur la liste d'envies.
- **Affichage :** sur la liste d'envies, chaque envie indique le prix en boutique le plus bas et le nombre d'annonces Kleinanzeigen avec le prix le plus bas, ainsi qu'un badge pour les nouvelles alertes ; en haut apparaît « x nouvelles offres ». L'aperçu affiche une indication « Alerte de prix ».
- **Offres** (bouton de l'envie) affiche toutes les offres trouvées avec prix, prix précédent, lieu, date et « Envoi possible » ; « Ouvrir » affiche l'offre dans le navigateur, « Masquer » masque définitivement une annonce inadaptée. Tu y règles aussi un **terme de recherche propre** et des **mots à exclure**, désactives l'alerte pour l'envie et vois l'**historique des prix** des boutiques. À la fermeture, les alertes sont considérées comme vues.
- **Écartées :** les recherches, les appareils défectueux et pour bricoleurs (d'après les mots du titre), ainsi que les accessoires et offres d'appel via le seuil de prix : annonces sous 30 % du prix cible (réglable). Un « Hydrasynth avec Decksaver » reste donc dans la liste.
- **Paramètres → Alerte de prix :** vérification automatique, Kleinanzeigen et recherche en boutique activées/désactivées, seuil pour les accessoires, « Vérifier les prix maintenant » et journal des requêtes (online.log).

### Envies depuis le téléphone (Telegram) {#telegram}

Tu as repéré quelque chose en déplacement ? Envoie-le à ton propre bot Telegram – l'application le récupère.

- **Configuration (une fois) :** dans Telegram, ouvre @BotFather, envoie /newbot, choisis un nom et copie la clé d'accès (token). Colle-la dans Paramètres → Envies par Telegram et clique sur « Enregistrer et vérifier » ; puis « Connecter » et envoie /start à ton bot. La clé est enregistrée chiffrée uniquement sur cet ordinateur – à saisir à nouveau sur le deuxième ordinateur.
- **Envoyer :** un lien de boutique (p. ex. via « Partager » dans l'application Thomann) ou un nom d'appareil, avec prix cible si tu veux : « Moog Labyrinth jusqu'à 650 € ». Un nombre avec € ou EUR, ou après « jusqu'à », « max. » ou « bis », compte comme prix – les numéros de modèle comme « Behringer 2600 » restent dans le nom. /hilfe affiche un petit guide.
- **Récupérer :** au démarrage puis toutes les 15 minutes tant que l'application tourne (désactivable), ou avec « Récupérer maintenant ». Le bot répond « 📥 Dans la boîte d'entrée de la liste d'envies : … ».
- **Reprendre :** la liste d'envies affiche « x envies depuis le téléphone », l'aperçu une indication. « Reprendre » ouvre « Nouvelle envie » avec nom, prix cible et – pour un lien de boutique – les données de la page produit ; « Ignorer » supprime l'entrée. Ensuite, l'alerte de prix s'applique automatiquement.
- Seuls les messages du chat connecté sont acceptés. Telegram conserve les messages non lus environ 24 heures – si l'application est restée fermée plus longtemps, les messages plus anciens sont perdus.

### Application Android (copie pour téléphone) {#android}

Tes données restent locales dans l'application Windows. Si tu le souhaites, elle dépose une **copie pour l'application Android** dans Google Drive.

- **Configuration (Windows) :** installer « Google Drive pour Windows » et s'y connecter. Sous **Paramètres → Application Android (copie pour téléphone)**, activer « Créer la copie pour téléphone sur cet ordinateur » et choisir un dossier dans Google Drive, p. ex. « StudioInventory-Handy » dans « Mon Drive ». La copie est écrite à la fermeture ou avec « Mettre à jour maintenant ».
- **Contenu :** les mêmes sections et données que la WebView (Paramètres → WebView). Clés de licence, identifiants, factures et manuels ne vont jamais dans la copie.
- **Installer l'application Android :** charger le fichier `StudioInventory_Android_v….apk` sur le téléphone et l'ouvrir ; Android demande une fois si les applications de cette source peuvent être installées.
- **Premier démarrage :** « Handy-Kopie in Google Drive wählen » et toucher le fichier `StudioInventory-Handy.zip`. L'application mémorise le fichier, récupère le dernier état au démarrage et l'affiche aussi hors ligne. « Aktualisieren » en haut recharge l'état.
- **Nouvelle envie sur le téléphone :** « Neuer Wunsch … » – nom, prix cible, lien, note – « Weiter » et choisir comme emplacement le dossier **vom-handy** à côté de la copie. L'application Windows récupère l'envie au démarrage et toutes les 5 minutes dans **Envies depuis le téléphone** sur la liste d'envies ; tu l'y acceptes ou la rejettes.
- La première version de l'application Android est uniquement en allemand.

## Vente {#sale}

Les appareils avec le statut « à vendre ».

- **Prix suggéré** à partir de la médiane des prix d'occasion Reverb.
- **Texte d'annonce** pour Kleinanzeigen : choisis l'état, le contenu, l'expédition et le prix – le texte est créé automatiquement. Il apparaît dans la langue choisie.
- **Vendu :** saisis le montant et la date ; l'appareil passe dans l'historique des ventes.

## Eurorack {#eurorack}

Tes boîtiers à leur largeur réelle (p. ex. 2 × 140 HP) avec tous les modules installés.

- Déplace les modules par **glisser-déposer** – dans un boîtier, entre boîtiers et vers le rack virtuel « Non installé ».
- Un clic sur un module ouvre ses détails.

## Plan du studio {#studio}

Le câblage de ton studio – audio, MIDI, USB et alimentation :

- **Connexions par appareil :** dans l'éditeur d'appareil, sous **Connexions & plan du studio**, tu crées les prises d'un appareil – sorties et entrées audio (avec type, p. ex. Line mono), MIDI Out/Thru et In, USB (prise de l'appareil ou ports d'un hub). « Paire stéréo L/R » ou « plusieurs … » (numérotées à la suite) vont plus vite. Pour chaque prise, tu choisis **l'appareil et la connexion** à l'autre bout ; s'il n'y a pas de connexion adaptée, elle est créée. Un câble n'est enregistré qu'une fois et apparaît pour les deux appareils.
- **Afficher dans le plan du studio :** activable ou non par appareil. Les modules Eurorack, logiciels et accessoires sont masqués par défaut ; active l'option pour donner des connexions à un module.
- **Fonction :** appareil normal, **patchbay, console, interface audio, routeur MIDI ou hub USB**. Ces appareils ont des connexions numérotées (nombre dans l'éditeur ou via « Modifier le nombre ») et leur propre onglet dans le plan du studio. Une **patchbay** a des points avec **une entrée en haut** (source) et **une sortie en bas** (destination) – 48 prises par face font 24 points.
- **Onglet par appareil :** vue d'ensemble en face avant – pour la patchbay deux rangées « Haut · entrées » et « Bas · sorties » avec appareil et connexion, pour la console les canaux avec source et origine (p. ex. « ← PX3000 · Point 1 ← Protein · Out 1 »). En dessous, l'affectation à modifier ; les changements sont enregistrés immédiatement.
- **Chemin du signal complet :** à travers les patchbays, l'éditeur, le plan du studio et « Où est branché … ? » affichent tout le chemin, p. ex. « Out 1 → PX3000 · Point 1 → RX1202FX · K1 ». Les points en mode « Séparé » l'interrompent.
- **Racks & alimentation :** crée les racks 19" avec leur nombre d'unités (U) et les multiprises (éventuellement avec leur propre U dans le rack). Tu choisis librement la position d'une multiprise en la créant ou en la modifiant dans la liste des U (libres et occupées sont signalées, les occupées ne peuvent pas être choisies) ou « pas d'U » pour un montage à l'arrière ou sur le côté. Un clic sur une U libre installe un appareil, y crée une nouvelle multiprise ou y place une multiprise existante ; un clic sur une prise branche un appareil ; un clic droit le retire ou débranche. Dans l'éditeur d'appareil, sous **Rack & alimentation**, tu choisis directement rack, U supérieure, hauteur, multiprise et prise. « Encore à faire » montre les appareils rack sans place et les appareils sans prise.
- **Canaux MIDI :** quel appareil reçoit sur quel canal – les doubles affectations sont signalées.
- **Où est branché … ?** liste toutes les connexions d'un appareil avec l'autre bout et le chemin ; en dessous, les appareils pas encore câblés.
- Chaque onglet peut être exporté **en PDF** (patchbay avec face avant, racks & alimentation avec affectation des U et des prises).
- Au premier démarrage de 1.30.0, l'affectation existante est reprise ; les numéros de connexion manquants sont déduits du point ou du canal.

## Câbles {#cables}

Le stock de câbles en **quantités par type de câble** et la comparaison avec le plan du studio :

- **Stock :** avec « Ajouter un type de câble », tu crées p. ex. « jack 6,3 mono – jack 6,3 mono, 1 m, 12 pièces » – avec fiche A et B, longueur, quantité, couleur, emplacement et note. Tu modifies la quantité directement avec − et +. « dans le plan du studio » indique combien sont utilisés, « libre » le reste.
- **Prises :** pour que le programme sache quel câble une connexion nécessite, saisis la **prise** de chaque connexion audio dans l'éditeur d'appareil sous « Connexions & plan du studio » (jack 6,3 mono/TRS, XLR, combo XLR/jack, mini-jack, RCA …). Pour la patchbay, la console, l'interface, le routeur MIDI et le hub USB, le choix « Prises » s'applique à toutes les connexions numérotées à la fois. Pour MIDI et USB, la prise est déjà le choix « Prise ».
- **De quoi ai-je besoin ?** Pour chaque connexion du plan du studio, le programme cherche un type de câble adapté et libre dans le stock (une prise combo convient à XLR et jack). Ce qui manque est regroupé par paire de fiches – à mettre **sur la liste d'envies** un par un ou tous en un clic. Les connexions sans prise sont listées avec les appareils concernés.
- **Câbles dans le plan du studio :** chaque connexion avec fiches, câble et statut (disponible, attribué, manquant, prise manquante). Au lieu de « automatique », tu peux attribuer un type de câble, p. ex. le câble de 5 m pour la longue distance. Seuls les types de câble dont les fiches conviennent aux prises sont proposés ; si la prise manque, le choix est verrouillé. « seulement ouverts » n'affiche que ce qui manque.
- **Câbles d'alimentation :** dans l'éditeur d'appareil, sous « Rack & alimentation », tu choisis le câble d'alimentation d'un appareil dans le stock (blocs secteur : « pas de câble d'alimentation ») ; il est alors aussi compté.
- **PDF / Imprimer :** stock, liste des manquants et câbles dans le plan du studio.

## Logiciels {#software}

Tout ce qui tourne sur tes ordinateurs : DAW, plugins, banques de sons, éditeurs, pilotes et utilitaires.

- **Licence :** type, gestionnaire de licences (iLok, Native Access …), compte (e-mail), clé de licence (masquée ; afficher/copier), activations, transférabilité. Les mots de passe ne sont volontairement pas enregistrés.
- **Abonnements :** renouvellement, coût annuel et délai de résiliation – rappel 60 jours à l'avance.
- **Installation :** sur quel ordinateur (l'ordinateur actuel est signalé), chemin, taille, page de téléchargement, configuration requise.
- **Installeurs :** autant de fichiers d'installation que nécessaire par logiciel, p. ex. pour Windows et macOS. La plateforme est reconnue à l'extension (.exe/.msi → Windows, .dmg/.pkg → macOS, .deb/.AppImage → Linux ; pour .zip d'après le nom du fichier) et peut être modifiée dans la liste. La check-list de réinstallation indique l'installeur adapté à chaque ordinateur.
- **Appareils :** un logiciel peut appartenir à plusieurs appareils (p. ex. un pilote pour deux appareils).
- **Liste de réinstallation :** PDF par ordinateur – d'abord gestionnaires de licences et comptes, puis chaque logiciel à cocher.

## Fichiers {#files}

La page « Fichiers » montre tous les fichiers de ton studio dans quatre onglets :

- **Documents :** manuels, guides de démarrage, factures et justificatifs.
- **Firmware :** entrées de firmware de tous les appareils avec leurs fichiers ; le rôle d'un fichier (mise à jour, journal des modifications, instructions, outil de mise à jour) se change dans le menu.
- **Logiciels et pilotes :** tous les logiciels avec leurs installeurs (par plateforme) et appareils.
- **Sons et presets :** fichiers SysEx, presets et packs d'échantillons avec notes.

Chaque ligne a un menu (⋯) avec Ouvrir, Afficher dans l'Explorateur et Supprimer ; « Ouvrir le dossier » mène au dossier de rangement correspondant.

### Dossiers de rangement et analyse au démarrage

Les fichiers se trouvent dans des dossiers à côté du dossier de données : **Rechnungen (factures), Manuals, Software, Firmware, Treiber (pilotes), Presets, Samples** (sous-dossiers autorisés) ; la base de données ne stocke que des références. Au démarrage, le programme détecte les nouveaux fichiers et les attribue automatiquement à l'appareil ou au logiciel correspondant – selon le dossier comme document, fichier de firmware, pilote ou son. Les cas incertains apparaissent dans la boîte de dialogue « Attribuer les nouveaux fichiers ». Les nouvelles factures PDF (Thomann, Amazon, Gear4music, etc.) sont lues ; date d'achat, revendeur, prix et garantie sont repris.

## Statistiques {#statistics}

- **Statistiques :** valeur totale, valeur de marché estimée, valeur par catégorie, appareils par fabricant et par statut – avec **PDF / Imprimer** comme rapport.
- **PDF / Imprimer sur chaque page d'aperçu :** appareils (la liste affichée, avec filtre et tri ; plus la **liste pour l'assurance** avec photos, numéros de série, valeurs actuelles et sous-totaux), liste d'envies, ventes (à vendre et vendus avec recette), Eurorack (rangées, position HP et occupation par boîtier), plan du studio, logiciels (liste affichée, par type, sans clés de licence), fichiers (liste de l'onglet actuel) et statistiques. Chaque rapport ouvre un aperçu avec « Enregistrer en PDF » et « Imprimer ».
- **Export CSV** de l'inventaire pour Excel, sauvegarde de la base de données et ouverture du dossier de données sous « Export et sauvegarde ».

## Paramètres {#settings}

En haut se trouvent des liens vers toutes les sections ; en faisant défiler, une barre avec les mêmes liens et « Haut de page » reste visible.

- **Apparence :** choisir un thème (Studio Teal, Clair, Vintage Amp, Synthwave, Aluminium) – valable pour cet ordinateur.
- **Langue et « Date et nombres » :** effet immédiat, sans redémarrage (voir « Langue et traductions »).
- **Dossiers de rangement :** modifier l'emplacement des sept dossiers.
- **Boutiques :** ajouter tes propres boutiques avec une adresse de recherche, choisir des favorites et tester la récupération des données.
- **Données et sauvegarde :** choisir le dossier de données (si le nouveau dossier contient déjà des données, le programme demande s'il faut les **utiliser** ou les **écraser** avec l'inventaire actuel – avant d'écraser, la base existante est sauvegardée dans le sous-dossier Backups du dossier cible), **Déplacer le dossier de données** (déplacer le dossier de données et les dossiers de stockage avec tout leur contenu vers n'importe quel emplacement ; le déplacement a lieu au redémarrage, les fichiers déjà présents à la destination ne sont jamais écrasés), afficher et restaurer les sauvegardes, définir le nombre de sauvegardes conservées, « Vérifier la qualité des données … ».
- **Dossiers de stockage :** si un dossier de stockage pointe encore vers un emplacement ancien ou disparu (p. ex. après le déplacement du dossier de projet), le programme le remet par défaut au démarrage ; les dossiers choisis volontairement et existants sont conservés.
- **Deuxième destination de sauvegarde :** copie supplémentaire sur un disque externe (voir « Données, synchronisation et sauvegarde »).
- **Alerte de prix :** vérification automatique, sources et seuil pour les accessoires (voir « Alerte de prix » sous Liste d'envies).
- **Envies par Telegram :** connecter ton propre bot (voir « Envies depuis le téléphone » sous Liste d'envies).
- **WebView (vue mobile) :** créer une page web de l'inventaire pour le téléphone et choisir ce qu'elle affiche (voir « WebView »).
- **À propos :** numéro de version et provenance des données en ligne ; StudioInventory est un programme de **DoeKlong** (logo en haut de la carte).

## WebView (vue mobile) {#webview}

La WebView est une **page web en lecture seule** de ton inventaire pour le téléphone – p. ex. en magasin : « Est-ce que je l'ai déjà ? ».

- **Emplacement :** l'application écrit la page dans le dossier de sortie – par défaut le dossier **WebView** du dossier de projet (à côté de **Data**), au choix dans Paramètres → WebView avec « Changer de dossier … » : `index.html`, `data.js` avec les données, les aperçus dans le dossier `img` et les fichiers pour l'installer comme application (`manifest.webmanifest`, `sw.js`, `icon.png`). Tu intègres toi-même le dossier dans ton serveur web, p. ex. dans la Web Station du Synology.
- **Mise à jour :** automatiquement à la fermeture de l'application (désactivable) ou dans Paramètres → WebView avec « Mettre à jour maintenant » ; aussi via la recherche (Ctrl+K) « Mettre à jour la WebView ». « Ouvrir dans le navigateur » affiche la page directement depuis le PC.
- **Ce qui est affiché se règle dans les paramètres :**
  - **Sections :** liste d'envies, appareils vendus, logiciels, câbles, racks et alimentation. « Appareils » est toujours inclus.
  - **Informations sur les appareils :** images, numéro d'inventaire, description, caractéristiques techniques, emplacement, alimentation, connexions du plan du studio, liens, numéro de série, date d'achat et revendeur, garantie, prix d'achat ou prix souhaité, valeur marchande, prix demandé et notes. Nom, fabricant, catégorie et statut sont toujours inclus.
  - **Titre de la page**, p. ex. le nom de ton studio.
- **Jamais exportés :** clés de licence, e-mails de compte, identifiants et fichiers (factures, manuels). Les prix et numéros de série sont désactivés au départ – ne les active que si la page n'est pas librement accessible depuis Internet (p. ex. réseau domestique uniquement, via VPN ou avec la protection par mot de passe du serveur web).
- **Sur le téléphone :** champ de recherche en haut (« Est-ce que je l'ai déjà ? ») avec une indication si l'appareil est déjà dans l'inventaire ou sur la liste d'envies ; filtre par catégorie ; un appui ouvre la fiche détaillée. En bas les onglets Appareils, Liste d'envies, Logiciels, Câbles et Racks. La page suit le mode clair/sombre du téléphone et s'affiche dans la langue de l'application.
- **Comme application sur l'écran d'accueil :** via « Ajouter à l'écran d'accueil » dans le navigateur. Si la page est servie en https, elle garde le dernier état et fonctionne aussi sans connexion.

## Données, synchronisation et sauvegarde {#data}

- La base de données se trouve dans **Data\inventar.db**. Avec Synology Drive ou équivalent, tu travailles avec les mêmes données sur plusieurs ordinateurs – mais sur un seul à la fois.
- À la fermeture, une **sauvegarde** est créée dans Data\Backups (uniquement après des modifications). La restauration se fait via les paramètres.
- Avant les conversions importantes, le programme crée en plus sa propre sauvegarde.
- Si le programme détecte des copies de conflit de la synchronisation, il t'avertit au démarrage.
- **Déplacer le dossier de projet :** tu peux déplacer ou renommer à tout moment tout le dossier de projet (avec Data, Rechnungen, Manuals …) – toutes les références sont enregistrées de façon relative. Au démarrage suivant, le programme le cherche près de l'ancien emplacement ; s'il ne le trouve pas, tu le sélectionnes à nouveau avec « Choisir le dossier … ».

### Deuxième destination de sauvegarde

- Sous Paramètres → **Deuxième destination de sauvegarde**, tu choisis un dossier hors du dossier du projet, p. ex. sur un disque externe. La destination ne vaut que pour cet ordinateur.
- La base de données y est sauvegardée à la fermeture (état actuel et 30 versions datées). Images et dossiers de rangement sont synchronisés en arrière-plan environ une minute après le démarrage ; « Sauvegarder maintenant » lance la synchronisation tout de suite.
- **Rien n'est jamais supprimé** dans la destination. Si un fichier disparaît du dossier du projet – p. ex. à cause d'une erreur de synchronisation –, la copie est conservée. Un fichier modifié ne remplace l'ancien qu'après le déplacement de celui-ci vers **_Ersetzt\date**.
- Le dossier **StudioInventory-Sicherung** a la même structure que le dossier du projet et peut être ouvert directement comme dossier de données en cas d'urgence (Paramètres → Changer le dossier de données → le dossier Data qu'il contient).
- Si le disque n'est pas branché, la sauvegarde est ignorée ; après 14 jours sans sauvegarde, un bandeau apparaît dans la vue d'ensemble.

### Vérifier la qualité des données

- Accessible depuis la vue d'ensemble (état des données) et les paramètres. Le rapport indique : appareils sans numéro de série, sans justificatif d'achat, sans prix ou date d'achat, sans image, références à des fichiers manquants et doublons possibles (même numéro de série ou même fabricant et nom).
- Les boutons du haut filtrent par vérification. **Ouvrir** affiche l'appareil dans la fenêtre principale ; la fenêtre reste ouverte et se met à jour quand tu y reviens.
- **Masquer** masque une remarque durablement – p. ex. pour des câbles sans numéro de série ou plusieurs modules Eurorack identiques. « Afficher les remarques masquées » les fait réapparaître.
- **En PDF** crée le rapport des remarques en suspens.

## Langue et traductions {#language}

- **Langue :** allemand, anglais, français ou néerlandais – à changer dans les paramètres, effet immédiat.
- **Date et nombres :** format des dates, nombres et prix (p. ex. France 15/04/2025 · 1 299,00 €) ou automatiquement selon la langue.
- Les valeurs enregistrées comme les catégories et les statuts sont neutres et affichées dans la langue choisie.
- **Traductions personnelles :** Avec l'installateur, les fichiers de langue et d'aide se trouvent dans le dossier **Localization** du dossier du programme ; les fichiers du dossier Localization du dossier de projet (répertoire utilisateur) sont prioritaires – tes propres modifications suffisent. Sans installation (EXE seul), seul le dossier de projet est utilisé. le dossier **Localization** (dossier du projet) contient tous les fichiers de langue (**de.txt, en.txt, fr.txt, nl.txt**) et l'aide (**help-xx.md**) en entier – tu peux les modifier directement. Une ligne par texte : texte allemand, tabulation, traduction. Un nouveau fichier (p. ex. **it.txt**) est une nouvelle langue. Les textes sans traduction sont notés dans **fehlend-xx.txt**. « Recharger les traductions » dans les paramètres applique les modifications sans redémarrage.
- **Tes modifications sont conservées :** à chaque démarrage, le programme compare les fichiers avec sa propre version (sous-dossier **_original**). Les entrées que tu as modifiées restent, les nouveaux textes du programme sont ajoutés, tes entrées supplémentaires figurent à la fin. Un fichier d'aide modifié reste lui aussi ; la nouvelle version du programme est alors placée à côté sous le nom **help-xx.neu.md**. Retour à la version du programme : supprimer la ligne ou le fichier. Détails dans LIESMICH.txt dans le même dossier.

## Interface et thèmes {#appearance}

- **Barre latérale :** organisée en Inventaire, Studio, Logiciels et fichiers et Système. La flèche en haut la replie en icônes (valable pour cet ordinateur).
- **Rechercher (Ctrl+K) :** le champ de recherche de la barre de titre trouve appareils, logiciels, fichiers (manuels, firmware, sons, installeurs), notes et commandes comme « Nouvel appareil » ou « Sauvegarder maintenant ». Les flèches choisissent, Entrée ouvre, Maj+Entrée affiche un fichier dans l'Explorateur.
- **Catalogue :** en vue liste, les en-têtes de colonne trient (nouveau clic = ordre inverse). Avec Ctrl/Maj+clic ou Ctrl+A, tu sélectionnes plusieurs appareils pour changer le statut ou la catégorie, définir des favoris, créer un PDF ou les supprimer (une sauvegarde est faite avant). Clavier : Entrée ouvre, F2 modifie, Suppr supprime.
- **Détails de l'appareil :** en faisant défiler, une barre de navigation apparaît en haut vers les images, notes, données, documents, firmware, logiciels, sons et l'entretien.
- **Vue d'ensemble :** toutes les remarques (factures, nouveaux fichiers, entretien, abonnements, sauvegarde) sont réunies dans une carte repliable.
- **Messages courts** en bas à droite confirmant des actions comme « Sauvegarde créée » ; ils disparaissent seuls, un clic les ferme.
- **Taille d'affichage :** Compact, Normal, Grand ou Très grand (Paramètres → Apparence, par ordinateur).
- **Les boîtes de dialogue** se ferment avec Échap ou Ctrl+W ; les boutons signalés avec Tab s'utilisent au clavier.

### Thèmes

- **Thèmes :** Studio Teal, Clair, Vintage Amp, Synthwave, Aluminium et **Contraste élevé** (noir, blanc, jaune) – un clic choisit, l'interface change aussitôt de couleur.
- **Couleur d'accent :** comme le thème, la couleur d'accent de Windows ou une couleur personnelle – boutons, sélection, logo et mises en évidence en dérivent.
- **Changer automatiquement :** comme Windows (clair/sombre) ou selon l'heure ; choisir un thème clair et un thème sombre.
- **Décor :** le motif en haut à droite – assorti au thème (potentiomètres, lampes, grille et soleil, faders) ou désactivé. **Police :** par défaut ou une autre police.
- **Thèmes personnels :** « Créer un thème personnel … » ouvre l'éditeur avec aperçu en direct ; un clic droit sur un thème le prend comme modèle. Les thèmes personnels sont des fichiers texte dans le dossier **Skins** du dossier du projet (valables sur tous les ordinateurs, mode d'emploi dans LIESMICH.txt) et peuvent aussi y être modifiés.
- **Studio et logo :** nom du studio, sous-titre, sigle et logo personnel pour la barre latérale, la couverture du manuel et les rapports PDF. Sans logo personnel et sans sigle, la barre latérale affiche le symbole DoeKlong ; un autre sigle apparaît en texte. **Couleurs PDF :** par défaut (sarcelle) ou la couleur d'accent du thème.

## Astuces et raccourcis {#tips}

- **F1 :** aide pour la page actuelle dans une fenêtre séparée (reste ouverte à côté du programme ; Échap la ferme).
- **Ctrl+K :** recherche globale d'appareils, logiciels, fichiers, notes et commandes.
- **Ctrl+N :** créer un nouvel élément sur la page actuelle – nouvel appareil, nouvelle envie, nouveau logiciel, nouveau module, ajouter un appareil …
- **F2 :** modifier l'appareil (dans le catalogue et les détails) ; **Suppr** supprime la sélection dans le catalogue.
- **Symboles :** le crayon modifie, la corbeille supprime, ⋯ ouvre d'autres actions – partout pareil.
- **Ctrl+V** dans les détails d'un appareil : coller une image du presse-papiers.
- Glisse des **images depuis le navigateur** directement sur la zone d'images d'un appareil.
- Les champs de date acceptent aussi des formes courtes comme « 04/2025 » ou « 2025 » ; l'icône calendrier ouvre le sélecteur de date.
- Tu peux saisir les prix avec une virgule ou un point.
