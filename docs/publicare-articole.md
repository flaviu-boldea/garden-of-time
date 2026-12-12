# Publicarea unui articol

## Pași

1. În GitHub, deschide **Issues → New issue → Articol nou**. Completează titlul (după „Articol:”), rezumatul, textul și data. Opțional, trage fotografiile în formular și scrie lângă ele ordinea sau o descriere; poți adăuga și surse ori o serie.
2. Trimite formularul. Copilot pregătește articolul, inclusiv descrierile accesibile ale fotografiilor. Nu este necesar să aprobi workflow-uri sau să verifici o previzualizare.
3. După ce Copilot termină, workflow-ul **Publish article** verifică modificările și le publică automat. Verificarea programată rulează la fiecare cinci minute; publicarea Azure poate dura suplimentar.

Numai cererile create de proprietar sau de un colaborator sunt atribuite automat. Fotografiile opționale JPG, JPEG, PNG sau WebP (maximum 20 MiB fiecare) sunt convertite la WebP, maximum 1600 px lățime, și puse temporar în `articole/_incoming/<numărul issue-ului>/`, pe ramura `articol-<numărul issue-ului>-photos`. Copilot le mută în articol; dacă nu există fotografii, lucrează direct de la `main`.

Publicarea automată se limitează la un articol nou și la actualizările listei, indexului și fluxului RSS. Modificările în alte fișiere, conflictele sau regulile de protecție a ramurii pot bloca publicarea; workflow-ul comentează pe issue, iar detaliile sunt în **Actions → Publish article**. Dacă pregătirea fotografiilor sau atribuirea eșuează, workflow-ul comentează pe issue. Corectează problema și elimină, apoi adaugă din nou eticheta `articol`. Dacă ramura fotografiilor există deja, șterge-o înainte de reîncercare.

## Configurare inițială

- Creează eticheta `articol` în repository, dacă nu există, și activează Copilot cloud agent.
- Creează secretul de repository `COPILOT_PAT` în **Settings → Secrets and variables → Actions**. Folosește un personal access token al unui utilizator cu licență Copilot și acces de scriere la repository: pentru un token fine-grained sunt necesare **Metadata: read** și **Actions, Contents, Issues, Pull requests: read and write**; pentru un token classic, scope-ul `repo`. Tokenul este folosit la atribuire, la commitul fotografiilor și la merge, astfel încât merge-ul să declanșeze publicarea Azure. Nu pune tokenul în issue sau în cod.
- Regulile `main` trebuie să permită merge fără aprobare sau verificări obligatorii pentru articole. Workflow-ul nu ocolește protecțiile ramurii. Atribuirea automată depinde de disponibilitatea API-ului Copilot; workflow-urile programate trebuie să fie activate.

## Detalii pentru pregătirea paginii

`articole/template.html` este șablonul pentru paginile statice. Copiază-l în `articole/<slug>/index.html`, înlocuiește substituenții cu text și atribute HTML escapate și folosește un slug din titlu, cu litere ASCII mici și cratime; la coliziuni adaugă `-2`, `-3` etc.

Adaugă fotografiile WebP pregătite lângă pagină și descrie fiecare imagine în `alt`, folosind descrierile furnizate sau redactând unele potrivite. Prima imagine din galerie este coperta; multiplică elementul `figure` pentru alte fotografii și elimină `figcaption` când nu există legendă. Fără fotografii, elimină galeria și `og:image`, folosește `"cover": null` în `articles.json` și creează un card fără imagine cu clasele `article-list-item article-list-item--no-cover`. Elimină paragraful seriei și secțiunea „Surse” când nu sunt necesare.

Actualizează lista unică `articole/articles.json`, apoi pagina `articole/index.html` (cele mai noi întâi) și `articole/rss.xml`, păstrând titlul, data, rezumatul, coperta și linkurile consecvente. Pentru publicarea automată, PR-ul trebuie să conțină doar aceste fișiere și noul dosar al articolului, cu `index.html` și eventual imagini WebP.
