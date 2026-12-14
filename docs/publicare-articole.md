# Publicarea unui articol

## Publicarea unui articol nou

1. În GitHub, deschide **Issues → New issue → Articol nou**. Completează titlul (după „Articol:”), rezumatul, textul și data. Opțional, trage fotografiile în formular și scrie lângă ele ordinea sau o descriere; poți adăuga și surse ori o serie.
2. Trimite formularul. Copilot pregătește articolul, inclusiv descrierile accesibile ale fotografiilor. Nu este necesar să aprobi workflow-uri sau să verifici o previzualizare.
3. Workflow-ul **Publish article** verifică modificările și le poate publica automat la actualizarea PR-ului. Nu există verificare programată; dacă Copilot termină după ultima actualizare a PR-ului, workflow-ul poate fi pornit manual din **Actions**. Publicarea Azure poate dura suplimentar.

Pentru un articol nou, slug-ul se generează o singură dată din titlu: literele mari devin mici, diacriticele sunt eliminate, cuvintele sunt separate prin cratimă, iar restul caracterelor sunt înlocuite cu cratimă. Dacă slug-ul este folosit deja, Copilot adaugă `-2`, `-3` și așa mai departe. Titlul poate fi corectat ulterior fără ca adresa articolului să se schimbe.

Numai cererile create de proprietar sau de un colaborator sunt atribuite automat. Fotografiile opționale JPG, JPEG, PNG sau WebP (maximum 20 MiB fiecare) sunt convertite la WebP, maximum 1600 px lățime, și puse temporar în `articole/_incoming/<numărul issue-ului>/`, pe ramura `articol-<numărul issue-ului>-photos`. Copilot le mută în articol; dacă nu există fotografii, lucrează direct de la `main`.

Pentru un articol nou, publicarea automată se limitează la noul articol și la actualizările listei, indexului și fluxului RSS. Modificările în alte fișiere, conflictele sau regulile de protecție a ramurii pot bloca publicarea; workflow-ul comentează pe issue, iar detaliile sunt în **Actions → Publish article**. Dacă pregătirea fotografiilor sau atribuirea eșuează, workflow-ul comentează pe issue. Corectează problema și elimină, apoi adaugă din nou eticheta `articol`. Dacă ramura fotografiilor există deja, șterge-o înainte de reîncercare.

## Configurare inițială

- Creează eticheta `articol` în repository, dacă nu există, și activează Copilot cloud agent.
- Creează și etichetele `articol-modificare` și `articol-stergere` pentru cererile de modificare sau ștergere.
- Creează secretul de repository `COPILOT_PAT` în **Settings → Secrets and variables → Actions**. Folosește un personal access token al unui utilizator cu licență Copilot și acces de scriere la repository: pentru un token fine-grained sunt necesare **Metadata: read** și **Actions, Contents, Issues, Pull requests: read and write**; pentru un token classic, scope-ul `repo`. Tokenul este folosit la atribuire, la commitul fotografiilor și la merge, astfel încât merge-ul să declanșeze publicarea Azure. Nu pune tokenul în issue sau în cod.
- Regulile `main` trebuie să permită merge fără aprobare sau verificări obligatorii pentru articole. Workflow-ul nu ocolește protecțiile ramurii. Atribuirea automată depinde de disponibilitatea API-ului Copilot.

## Detalii pentru pregătirea paginii

`articole/template.html` este șablonul pentru paginile statice. Copiază-l în `articole/<slug>/index.html`, înlocuiește substituenții cu text și atribute HTML escapate și folosește slug-ul stabil calculat la crearea articolului; la coliziuni adaugă `-2`, `-3` etc. Pentru modificări, păstrează dosarul și slug-ul existent, chiar dacă titlul se schimbă.

Adaugă fotografiile WebP pregătite lângă pagină și descrie fiecare imagine în `alt`, folosind descrierile furnizate sau redactând unele potrivite. Prima imagine din galerie este coperta; multiplică elementul `figure` pentru alte fotografii și elimină `figcaption` când nu există legendă. Fără fotografii, elimină galeria și `og:image`, folosește `"cover": null` în `articles.json` și creează un card fără imagine cu clasele `article-list-item article-list-item--no-cover`. Elimină paragraful seriei și secțiunea „Surse” când nu sunt necesare.

Actualizează lista unică `articole/articles.json`, apoi pagina `articole/index.html` (cele mai noi întâi) și `articole/rss.xml`, păstrând titlul, data, rezumatul, coperta și linkurile consecvente. Pentru publicarea automată, PR-ul trebuie să conțină doar aceste fișiere și noul dosar al articolului, cu `index.html` și eventual imagini WebP.

## Modificarea unui articol

1. Deschide **Issues → New issue → Modificare articol**.
2. În câmpul articol introdu slug-ul, de exemplu `reteta-de-natura-dimensiunea-1-din-8-linistea`, sau URL-ul complet al articolului.
3. Descrie modificările, inclusiv noul titlu dacă este cazul, textul de înlocuit sau noile fotografii. Pentru a schimba data, completează câmpul dedicat **Noua dată a publicării (opțional)** în format `YYYY-MM-DD` (de exemplu `2026-12-11`); lasă-l gol pentru a păstra data existentă.
4. Pentru fotografii noi sau înlocuitoare, indică ordinea, legenda și textul alternativ necesar. Copilot poate completa textul alternativ când acesta lipsește.
5. Trimite issue-ul cu eticheta `articol-modificare`.

Copilot caută articolul în `articole/articles.json`. Dacă nu-l găsește, comentează pe issue și nu deschide PR. Pentru o modificare validă, Copilot editează pagina doar în dosarul articolului existent și actualizează înregistrarea din `articles.json`, cardul din index și elementul RSS. Titlul se poate schimba, dar slug-ul, URL-ul și dosarul rămân neschimbate. Data publicării rămâne aceeași dacă nu este completat câmpul dedicat noii date.

Fotografiile eliminate sunt șterse; fotografiile rămase păstrează text alternativ nevid. Modificarea se limitează la dosarul articolului și la înregistrările lui din listă, index și RSS; alte articole, pagini, workflow-uri, configurări și fișiere social nu se schimbă.

## Ștergerea unui articol

1. Deschide **Issues → New issue → Ștergere articol**.
2. Introdu slug-ul sau URL-ul articolului și confirmă bifa obligatorie de ștergere.
3. Opcțional, scrie motivul. Trimite issue-ul cu eticheta `articol-stergere`.

După identificarea articolului, Copilot deschide un PR care elimină dosarul articolului cu pagina și fotografiile, înregistrarea din `articles.json`, cardul din index și elementul RSS. Dacă există `content/social/<slug>.md`, fișierul trebuie eliminat odată cu articolul. După merge, adresa veche `/articole/<slug>/` returnează 404.

## Verificare și publicare automată

Pentru modificare și ștergere, un PR Copilot finalizat și legat de o singură cerere eligibilă este verificat și îmbinat automat în `main`; workflow-ul Azure publică apoi modificarea. Nu este necesară o previzualizare, aprobarea separată a PR-ului sau apăsarea „Approve and run workflows”. Verificarea programată rulează la fiecare cinci minute, iar publicarea Azure poate dura suplimentar.

Sunt eligibile numai cererile create de proprietar sau de un colaborator și atribuite lui Copilot. La ștergere este obligatorie confirmarea din formular. Workflow-ul verifică operația, articolul identificat, fișierele permise și concordanța datelor; o cerere pentru un articol inexistent nu deschide PR. Cererile ambigue, modificările în afara domeniului permis, conflictele sau protecțiile ramurii pot bloca merge-ul și necesită intervenție manuală. Consultă comentariile de pe issue și **Actions → Publish article**; workflow-ul nu ocolește regulile de protecție.
