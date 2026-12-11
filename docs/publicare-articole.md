# Publicarea unui articol

## Pași

1. În GitHub, deschide **Issues → New issue → Articol nou**. Completează titlul (în câmpul de titlu al issue-ului, după „Articol:”), rezumatul, textul și data; trage fotografiile în formular și scrie o descriere alternativă pentru fiecare. Adaugă sursele și seria dacă este cazul.
2. Trimite formularul. Numai issue-urile create de proprietar sau de un colaborator pornesc atribuirea automată. Workflow-ul descarcă atașamentele GitHub în ordinea din issue, verifică imaginile JPG, JPEG, PNG sau WebP (maximum 20 MiB fiecare) și le pune în `articole/_incoming/<numărul issue-ului>/`, pe ramura `articol-<numărul issue-ului>-photos`. Apoi comentează lista fișierelor și atribuie issue-ul lui Copilot, pornind din acea ramură. Dosarul temporar este în afara site-ului publicat.
3. În PR, apasă **Approve and run workflows**. Așteaptă conversia fotografiilor, testele și publicarea previzualizării Azure. Dacă se adaugă un commit de conversie, așteaptă și rulările declanșate de acesta.
4. Verifică dacă PR-ul are baza `main` și, dacă nu, schimb-o în `main` înainte de merge. Copilot trebuie să mute fotografiile în dosarul articolului și să șteargă complet `articole/_incoming/` din PR; testele verifică absența acestuia. Deschide linkul de previzualizare și verifică textul, ordinea fotografiilor, descrierile și afișarea articolului. După verificări și aprobările necesare, apasă **Merge** pentru publicare.

Workflow-ul transformă imaginile JPG, JPEG și PNG adăugate în PR în fișiere WebP de cel mult 1600 px lățime și redimensionează fișierele WebP adăugate care depășesc această lățime. Originalele rămân în PR pentru a nu strica referințele existente; pagina trebuie să folosească variantele `.webp`. Verifică acest lucru în previzualizare. Conversia automată și commitul funcționează numai pentru ramuri din acest repository, nu pentru fork-uri. Dacă workflow-ul eșuează, verifică jurnalul Actions sau convertește imaginile manual.

Dacă pregătirea fotografiilor eșuează, workflow-ul lasă un comentariu și nu atribuie issue-ul. Verifică jurnalul Actions, atașamentele și dimensiunea lor; corectează issue-ul înainte de a încerca din nou prin eliminarea și readăugarea etichetei `articol`. Dacă ramura de staging a fost deja creată, șterge-o înainte de reîncercare. Dacă doar atribuirea a eșuat, poți atribui manual lui Copilot alegând ramura de staging ca bază și cerând mutarea fotografiilor și ștergerea dosarului temporar.

## Configurare inițială

- Creează eticheta `articol` în repository, dacă nu există, și activează Copilot cloud agent.
- Creează secretul de repository `COPILOT_PAT` în **Settings → Secrets and variables → Actions**. Folosește un personal access token al unui utilizator cu licență Copilot și acces de scriere la repository: pentru un token fine-grained sunt necesare **Metadata: read** și **Actions, Contents, Issues, Pull requests: read and write**; pentru un token classic, scope-ul `repo`. Secretul este folosit pentru atribuire și pentru commiturile fotografiilor, astfel încât acestea să declanșeze workflow-uri. Nu pune tokenul în issue sau în cod.
- Păstrează aprobarea workflow-urilor pentru PR-urile Copilot: workflow-ul Azure folosește un secret. Atribuirea automată depinde de disponibilitatea API-ului Copilot.

## Detalii pentru pregătirea paginii

`articole/template.html` este șablonul pentru paginile statice. Copiază-l în `articole/<slug>/index.html`, înlocuiește substituenții cu text și atribute HTML escapate și folosește un slug din titlu, cu litere ASCII mici și cratime; la coliziuni adaugă `-2`, `-3` etc.

Adaugă fotografiile WebP lângă pagină, la cel mult 1600 px lățime, și descrie fiecare imagine în `alt`. Prima imagine din galerie este coperta; multiplică elementul `figure` pentru alte fotografii și elimină `figcaption` când nu există legendă. Elimină paragraful seriei și secțiunea „Surse” când nu sunt necesare.

Actualizează lista unică `articole/articles.json`, apoi pagina `articole/index.html` (cele mai noi întâi) și `articole/rss.xml`, păstrând titlul, data, rezumatul, coperta și linkurile consecvente. Rulează testele înainte de publicare. Articolul de exemplu folosește text demonstrativ și fotografii existente din grădină.
