# Publicarea unui articol

## Pași

1. În GitHub, deschide **Issues → New issue → Articol nou**. Completează titlul (în câmpul de titlu al issue-ului, după „Articol:”), rezumatul, textul și data; trage fotografiile în formular și scrie o descriere alternativă pentru fiecare. Adaugă sursele și seria dacă este cazul.
2. Trimite formularul și așteaptă ca Copilot să deschidă un pull request (PR). Numai issue-urile create de proprietar sau de un colaborator pot porni atribuirea automată. Dacă atribuirea nu funcționează, atribuie issue-ul manual lui Copilot.
3. În PR, apasă **Approve and run workflows**. Așteaptă conversia fotografiilor, testele și publicarea previzualizării Azure. Dacă se adaugă un commit de conversie, așteaptă și rulările declanșate de acesta.
4. Deschide linkul de previzualizare din PR și verifică textul, ordinea fotografiilor, descrierile și afișarea articolului. După verificări și aprobările necesare, apasă **Merge** pentru publicare.

Workflow-ul transformă imaginile JPG, JPEG și PNG adăugate în PR în fișiere WebP de cel mult 1600 px lățime și redimensionează fișierele WebP adăugate care depășesc această lățime. Originalele rămân în PR pentru a nu strica referințele existente; pagina trebuie să folosească variantele `.webp`. Verifică acest lucru în previzualizare. Conversia automată și commitul funcționează numai pentru ramuri din acest repository, nu pentru fork-uri. Dacă workflow-ul eșuează, verifică jurnalul Actions sau convertește imaginile manual.

## Configurare inițială

- Creează eticheta `articol` în repository, dacă nu există, și activează Copilot cloud agent.
- Creează secretul de repository `COPILOT_PAT` în **Settings → Secrets and variables → Actions**. Folosește un personal access token al unui utilizator cu licență Copilot și acces de scriere la repository: pentru un token fine-grained sunt necesare **Metadata: read** și **Actions, Contents, Issues, Pull requests: read and write**; pentru un token classic, scope-ul `repo`. Secretul este folosit atât pentru atribuire, cât și pentru commitul imaginilor, astfel încât acesta să declanșeze o nouă previzualizare. Nu pune tokenul în issue sau în cod.
- Păstrează aprobarea workflow-urilor pentru PR-urile Copilot: workflow-ul Azure folosește un secret. Atribuirea automată depinde de disponibilitatea API-ului Copilot; dacă nu reușește, atribuie manual issue-ul lui Copilot.

## Detalii pentru pregătirea paginii

`articole/template.html` este șablonul pentru paginile statice. Copiază-l în `articole/<slug>/index.html`, înlocuiește substituenții cu text și atribute HTML escapate și folosește un slug din titlu, cu litere ASCII mici și cratime; la coliziuni adaugă `-2`, `-3` etc.

Adaugă fotografiile WebP lângă pagină, la cel mult 1600 px lățime, și descrie fiecare imagine în `alt`. Prima imagine din galerie este coperta; multiplică elementul `figure` pentru alte fotografii și elimină `figcaption` când nu există legendă. Elimină paragraful seriei și secțiunea „Surse” când nu sunt necesare.

Actualizează lista unică `articole/articles.json`, apoi pagina `articole/index.html` (cele mai noi întâi) și `articole/rss.xml`, păstrând titlul, data, rezumatul, coperta și linkurile consecvente. Rulează testele înainte de publicare. Articolul de exemplu folosește text demonstrativ și fotografii existente din grădină.
