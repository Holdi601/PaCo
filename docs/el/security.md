<!-- translated from docs/security.md @ 386ae9145f463b4d – edit the German source, not this file -->

# Ασφάλεια

Το PaCo υποθέτει δύο απειλές: **επιτιθέμενους από το Διαδίκτυο** (ο διακομιστής είναι δημόσια προσβάσιμος) και
**το παιδί στον υπολογιστή** (τυπικός λογαριασμός Windows, τεχνικά περίεργο, φυσική πρόσβαση στον υπολογιστή).

## Διακομιστής

| Μέτρο | Υλοποίηση |
|---|---|
| Μεταφορά | Μόνο HTTPS (δικός μας Kestrel-TLS με πιστοποιητικό Let's Encrypt, αυτόματη επαναφόρτωση κατά την ανανέωση), HSTS |
| Σύνδεση | ASP.NET Core Identity, κατακερματισμοί κωδικού PBKDF2, κωδικός ≥ 12 χαρακτήρων |
| 2FA | TOTP (RFC 6238, π.χ. Google Authenticator), **υποχρεωτικό** για όλους τους λογαριασμούς, 8 εφεδρικοί κωδικοί |
| Brute-Force | Κλείδωμα λογαριασμού μετά από 5 αποτυχημένες προσπάθειες (15 λεπτά), περιορισμός ρυθμού IP στις σελίδες σύνδεσης και στο API συσκευών |
| Λογαριασμοί | Καμία αυτοεγγραφή. Οι λογαριασμοί δημιουργούνται μόνο μέσω CLI (Υπερδιαχειριστής) ή συνδέσμου πρόσκλησης (7 ημέρες, μοναδικός). |
| Συνεδρίες | Cookies `__Host-`, `Secure`, `HttpOnly`, `SameSite=Strict`; Token Anti-Forgery για όλα τα φόρμες· «αποσύνδεση παντού» |
| Διαχωρισμός ενοίκων | Καθολικός φίλτρο ερωτήματος EF-Core στο `FamilyId` για **κάθε** πίνακα οικογένειας (προεπιλογή: τίποτα ορατό), επιπλέον προστασία εγγραφής στο `SaveChanges`, με δοκιμές |
| Προστασία περιηγητή | Αυστηρή Content-Security-Policy (όχι inline scripts), `X-Frame-Options: DENY`, `nosniff`, `no-referrer` |
| Συσκευές | Δικό σας τυχαίο token ανά συσκευή (256 bit), αποθηκεύεται μόνο το hash SHA-256. Ο κωδικός ζεύξης είναι μοναδικός, έγκυρος για 24 ώρες. |
| Container | Εκτελείται ως μη-root, σύστημα αρχείων μόνο για ανάγνωση, `no-new-privileges`, όλες οι δυνατότητες (capabilities) αφαιρούνται |

## Συναγερμοί, στιγμιότυπα οθόνης, Push

| Θέμα | Υλοποίηση |
|---|---|
| Ελαχιστοποίηση δεδομένων | Οι λέξεις-κλειδιά ελέγχονται **στον υπολογιστή**. Στον διακομιστή αποστέλλονται μόνο οι ενδείξεις με απόσπασμα έως 300 χαρακτήρων, ποτέ ολόκληρες συνομιλίες. Δεν υπάρχει keylogger. |
| Στιγμιότυπα οθόνης | Μόνο κατόπιν ρητής κλικ των γονέων. Αποθηκεύονται **κρυπτογραφημένα** με ASP.NET Data Protection εκτός του `wwwroot` και διαγράφονται μετά από 7 ημέρες. Η ανάκτηση γίνεται μόνο μέσω συνδεδεμένης σελίδας με φίλτρο οικογένειας: Μια ξένη ή μαντευόμενη ID οδηγεί σε «δεν βρέθηκε». |
| IDs | Τυχαία GUIDs (122 bit). Ακόμα και μια γνωστή ID δεν παρέχει πρόσβαση (φίλτρο οικογένειας, δοκιμασμένο). |
| Μεταφόρτωση | Οι συσκευές μπορούν να ανεβάσουν μόνο σε ανοιχτά αιτήματα της δικής τους οικογένειας για ένα δικό τους παιδί, μόνο JPEG, μέγ. 6 MB. |
| Push | Ιδιωτικός διακομιστής ntfy: ανώνυμη πρόσβαση μόνο για ανάγνωση, αποστολή μόνο με το token του PaCo. Το θέμα ανά οικογένεια είναι μυστικό (128 bit) και μπορεί να περιστραφεί. Οι ειδοποιήσεις iPhone μέσω ntfy.sh δεν περιέχουν περιεχόμενο. |

## Υπολογιστής παιδιών

| Angriff durch das Kind | Gegenmaßnahme |
|---|---|
| Programm beenden (Task-Manager) | Dienst und Sitzungs-Agent laufen als **SYSTEM**; ein Standardkonto kann sie nicht beenden. Der Dienst startet nach Absturz automatisch neu. |
| Dienst stoppen / deinstallieren | Erfordert Administratorrechte. Bei einer Deinstallation werden die Eltern informiert. Meldet sich ein PC gar nicht mehr (z. B. PaCo abgeschaltet), bekommen die Eltern nach einer einstellbaren Zahl von Tagen eine Push-Nachricht (Standard 7, pro Gerät), und eine weitere, sobald er wieder da ist. Steht der PC im Netzwerk des Servers, erkennt der optionale Wächter im Heimnetz schon nach 15 Minuten, dass der PC eingeschaltet ist, PaCo aber schweigt. |
| Regeldatei bearbeiten | Ordner `C:\ProgramData\PaCo` ist nur für SYSTEM/Administratoren lesbar. Regeln sind zusätzlich **vom Server signiert** (ECDSA P-256); manipulierte oder fremde Regeln werden abgelehnt. |
| Gerätedaten kopieren | `device.bin` ist mit DPAPI an diesen PC gebunden verschlüsselt. |
| Internet trennen | Regeln gelten **offline** weiter. Die Zeit wird lokal gezählt und später nachgemeldet. Offline gibt es **keine** zusätzliche Zeit, außer über einen Freischaltcode der Eltern. |
| Uhr / Zeitzone verstellen | Standardkonten dürfen die Uhr nicht stellen. Die Zeitzone wird ignoriert (es gilt die Zeitzone der Familie). Zurückgestellte Uhren werden gemeldet; online wird die Serverzeit verwendet. |
| Falscher Server (DNS-/hosts-Umleitung, eigener Proxy, „Platzhalter-Server“ mit mehr Zeit) | Die Verbindung ist TLS mit normaler Zertifikatsprüfung; die Serveradresse liegt geschützt in `C:\ProgramData\PaCo`, die hosts-Datei ist nur für Admins änderbar. Zusätzlich gilt: Regeln, Zusatzzeit und Updates sind mit dem beim Koppeln gespeicherten **Server-Schlüssel signiert**, und auch die **Serverzeit** zählt nur signiert, gebunden an Gerät und eine Zufallszahl (Nonce) der jeweiligen Anfrage – ein falscher Server kann weder Regeln noch Zeit fälschen oder alte Antworten wiederholen. Unsignierte Zeit wird verworfen und den Eltern gemeldet. |
| Freischaltcode raten | 100.000 Möglichkeiten, nach 5 Fehlversuchen exponentielle Sperre bis 60 min. Codes gelten nur für ein Kind, einen Tag und einmal. |
| Sperrbildschirm umgehen (Alt+Tab, Win-Taste, Task-Manager) | Der Sperrbildschirm läuft auf einem **eigenen Windows-Desktop**. Die Programme des Kindes sind dort nicht erreichbar, und ein Wächter schaltet sofort zurück. |
| Sitzungs-Agent sabotieren | Lässt sich der Sperrbildschirm nicht anzeigen, wird das Kind **abgemeldet** (fail closed). |
| Abgesicherter Modus (z. B. Umschalt + Neustart → Problembehandlung → Starteinstellungen, geht ohne Admin-Passwort) | Der Dienst ist für den abgesicherten Modus (mit und ohne Netzwerk) registriert und sperrt dort genauso – in der Test-VM geprüft. Den Eltern wird gemeldet, dass der PC im abgesicherten Modus gestartet wurde. |
| Systemwerkzeuge (Registry-Editor, Eingabeaufforderung, PowerShell, Skript-Hosts, winget) | Windows-Benutzerrichtlinien im Konto des Kindes (wie im Gruppenrichtlinien-Editor): `DisableRegistryTools`, `DisableCMD` (Batchdateien laufen weiter), PowerShell-Skripte aus, Windows Script Host aus, dazu `DisallowRun` mit allen gesperrten Programmen – Windows verweigert den Start mit einer Meldung. Was trotzdem startet, beendet PaCo. Jedes Werkzeug ist auf der Website einzeln sperr- und wieder freigebbar; die passende Richtlinie folgt automatisch. Die Schlüssel sind für das Kind nur lesbar; PaCo entfernt genau seine Werte wieder, wenn das Konto kein Kinderkonto mehr ist oder PaCo deinstalliert wird. |
| Apps selbst installieren (Microsoft Store, winget) | Der Store und winget sind standardmäßig gesperrt (auf der Website pro Kind abschaltbar). Die Windows-Richtlinie „Store deaktivieren“ wirkt nur in Enterprise/Education, deshalb sperrt PaCo die Store-App selbst. |
| Gesperrtes Programm umbenennen | Zusätzlich wird der Original-Dateiname aus den Versionsinformationen der Exe geprüft. |
| Anderer Browser / Inkognito | Browser-Richtlinien für Edge, Chrome und Firefox (Sperrlisten, SafeSearch, kein InPrivate). Andere Browser können gesperrt werden. Die Registry-Schlüssel sind für das Kind nur lesbar. |
| Mehrere Konten / Benutzerwechsel | Jede Sitzung wird einzeln überwacht. Neue Windows-Konten erscheinen auf der Website. |

## Έλεγχος ασφαλείας (Νοέμβριος 2026)

Μια δοκιμή διείσδυσης του διακομιστή (ιστότοπος, λογαριασμοί, διαχωρισμός οικογενειών, διεπαφή συσκευών) και ένας έλεγχος σκλήρυνσης του
πελάτη Windows δεν αποκάλυψαν κρίσιμα κενά· ο διαχωρισμός οικογενειών, η προστασία CSRF, η προστασία XSS και οι κεφαλίδες ασφαλείας άντεξαν
σε όλες τις δοκιμές. Μεταξύ άλλων διορθώθηκαν:

- Οι εγγενείς βιβλιοθήκες του πελάτη αποσυμπιέζονται στον προστατευμένο φάκελο `C:\ProgramData\PaCo\bundle` αντί για τον `C:\Windows\Temp`, ο οποίος είναι εγγράψιμος από όλους
  (προηγουμένως θα ήταν δυνατή η εισαγωγή DLL σε μια διαδικασία SYSTEM).
- Οθόνη κλειδώματος σε έναν επιτραπέζιο υπολογιστή με τυχαίο όνομα, προσβάσιμη μόνο από το SYSTEM· η υπηρεσία απαιτεί επιβεβαίωση,
  αλλιώς ο χρήστης αποσυνδέεται. Αν η σύνδεση διακοπεί κατά τη διάρκεια του κλειδώματος, γίνεται επίσης αποσύνδεση.
- Φάκελος δεδομένων: δημιουργείται anew κατά την αρχική εγκατάσταση και καθαρίζεται σε κάθε εκκίνηση (ξένοι ιδιοκτήτες, δικά μας
  δικαιώματα, συνδέσεις). Ενημερώσεις: δεν ακολουθούνται οι συνδέσεις, περιορισμένο μέγεθος, το αρχείο είναι κλειδωμένο μέχρι την εκκίνηση.
- Τα υπογεγραμμένα έγγραφα έχουν έναν τύπο (κανόνες, ενημέρωση, ώρα) και δεν μπορούν να ανταλλαχθούν μεταξύ τους.
- Κωδικοί απελευθέρωσης: κλειδί ανά χρήστη αντί για οικογένεια· ένας υπολογιστής λαμβάνει μόνο τα κλειδιά των χρηστών του.
- Διακομιστής: τα πρότυπα συσκευών γίνονται δεκτά μόνο ως γνωστά κείμενα με απλούς placeholders (προηγουμένως μπορούσαν να
  παγώσουν σελίδες), όρια ποσότητας και προθεσμίες διατήρησης για δεδομένα συσκευών, οι κωδικοί Authenticator ισχύουν μία φορά,
  οι συνεδρίες είναι server-side (η αποσύνδεση τις τερματίζει πραγματικά), δεν υπάρχουν συμπεράσματα για υπάρχοντες λογαριασμούς, push στην οικογένεια
  όταν ο διαχειριστής του διακομιστή προσκαλεί κάποιον ή δημιουργεί έναν σύνδεσμο πρόσβασης, έλεγχος ταυτότητας συσκευής πριν την ανάγνωση δεδομένων.
- Τακτικά: ανάλυση CodeQL και έλεγχος για ευάλωτα πακέτα (GitHub Actions, εβδομαδιαία), Dependabot.

Επίσης υλοποιημένα (Νοέμβριος 2026):

- **Υπογραφή έκδοσης** με ένα κλειδί offline (μόνο στον υπολογιστή του προγραμματιστή)· ο διακομιστής αναλαμβάνει μόνο υπογεγραμμένες εκδόσεις.
- **Κρυπτογραφημένα μυστικά**: τα κλειδιά 2FA, οι κωδικοί έκτακτης ανάγκης, τα κλειδιά οικογένειας και τα κλειδιά υπογραφής βρίσκονται μόνο
  κρυπτογραφημένα· η θήκη κλειδιών είναι κρυπτογραφημένη με τον κύριο κλειδί από το `.env` (όχι στον φάκελο δεδομένων).
  Οι κωδικοί πρόσβασης αποθηκεύονται ούτως ή άλλως μόνο ως μη αναστρέψιμο hash – ούτε ο διαχειριστής του διακομιστή μπορεί να τους διαβάσει.
- **Επαναληπτική ερώτηση κωδικού πρόσβασης** πριν από νέους κωδικούς έκτακτης ανάγκης ή την επαναδιαμόρφωση της εφαρμογής Authenticator.
- Ο υπεραδμινιστής μπορεί να επαναφέρει **μόνο τον κωδικό πρόσβασης**, **μόνο το 2FA** ή **και τα δύο**. Ένας σύνδεσμος κωδικού πρόσβασης δεν ανοίγει
  ποτέ μόνος του τον λογαριασμό (το 2FA παραμένει απαραίτητο)· η οικογένεια λαμβάνει μια ειδοποίηση push σε κάθε περίπτωση.
- **Κρυπτογραφημένη νυχτερινή αντιγραφή ασφαλείας** σε ένα δεύτερο NAS (βλ. docs/operations.md).

## Γνωστοί περιορισμοί

- **Φυσική πρόσβαση με γνώσεις διαχειριστή ή BIOS** (εκκίνηση από USB, προώθηση του ρολογιού του BIOS) μπορεί να παρακάμψει
  οποιαδήποτε λογισμική λύση. Γι' αυτό απαιτούνται κωδικός BIOS και μυστικός κωδικός διαχειριστή.
- Ο **Χρόνος μάθησης** αναγνωρίζει τις εφαρμογές μάθησης από το όνομα του προγράμματος και την περιγραφή του, ενώ τις ιστοσελίδες μάθησης
  από τη γραμμή διεύθυνσης του browser. Όποιος τροποποιήσει σκόπιμα την περιγραφή ενός παιχνιδιού θα μπορούσε να το παριστάνει ως εφαρμογή μάθησης.
- **Λειτουργία μάθησης**: Το PaCo κλείνει μόνο προγράμματα με παράθυρο που ανήκουν στον λογαριασμό του παιδιού, καθώς και γνωστούς
  αναπαραγωγείς μουσικής και ηχητικών βιβλίων στο tray και κατά την εκκίνηση όλους τους browsers μία φορά. Ένας άγνωστος αναπαραγωγέας που συνεχίζει να παίζει
  στο παρασκήνιο χωρίς παράθυρο δεν θα εντοπιστεί. Ο Firefox εφαρμόζει το «μόνο σελίδες μάθησης» μόνο μετά από επανεκκίνηση (την οποία
  προκαλεί το PaCo κατά την εκκίνηση της λειτουργίας μάθησης). Το PaCo αναγνωρίζει μεμονωμένες σελίδες από τη γραμμή διεύθυνσης· αν μια σελίδα αλλάξει εσωτερικά σε
  άλλο περιεχόμενο (π.χ. ένα άλλο βίντεο YouTube), η καρτέλα κλείνει.
- **Πολλοί υπολογιστές εκτός σύνδεσης ταυτόχρονα**: Κάθε υπολογιστής γνωρίζει τη χρήση των άλλων μόνο μέχρι την τελευταία επικοινωνία.
- Οι **φίλτρα web** λειτουργούν σε Edge, Chrome και Firefox. Για ένα δίκτυο-wide φίλτρο (όλες οι συσκευές, συμπεριλαμβανομένων κινητών) μπορεί κανείς
  να λειτουργήσει επιπλέον έναν DNS φίλτρο όπως το AdGuard Home.
- **Σκόπιμα μη αποκλεισμένα**, ώστε ο υπολογιστής να παραμένει χρήσιμος: Διαχείριση εργασιών, Ρυθμίσεις/Πίνακας ελέγχου, παράθυρο Εκτέλεσης και προγράμματα στον φάκελο χρήστη (το AppLocker/περιορισμός λογισμικού θα μπλόκαρε παιχνίδια όπως Roblox, Minecraft ή Discord). Ένα παιδί μπορεί με τη Διαχείριση εργασιών να τερματίσει μόνο τα δικά του προγράμματα, όχι το PaCo.
- Το πρόγραμμα εγκατάστασης δεν είναι υπογεγραμμένο με κώδικα, γι' αυτό το Windows SmartScreen εμφανίζει μια προειδοποίηση.

## Αναφορά ευπάθειας ασφαλείας

Παρακαλώ μην την αναφέρετε δημόσια ως Issue, αλλά απευθείας στον διαχειριστή του repository.
