# Publicarea unui articol

`articole/template.html` este șablonul pentru paginile statice. Copiază-l în `articole/<slug>/index.html`, înlocuiește substituenții cu text și atribute HTML escapate și folosește un slug din titlu, cu litere ASCII mici și cratime; la coliziuni adaugă `-2`, `-3` etc.

Adaugă fotografiile WebP lângă pagină, la cel mult 1600 px lățime, și descrie fiecare imagine în `alt`. Prima imagine din galerie este coperta; multiplică elementul `figure` pentru alte fotografii și elimină `figcaption` când nu există legendă. Elimină paragraful seriei și secțiunea „Surse” când nu sunt necesare.

Actualizează lista unică `articole/articles.json`, apoi pagina `articole/index.html` (cele mai noi întâi) și `articole/rss.xml`, păstrând titlul, data, rezumatul, coperta și linkurile consecvente. Rulează testele înainte de publicare. Articolul de exemplu folosește text demonstrativ și fotografii existente din grădină.
