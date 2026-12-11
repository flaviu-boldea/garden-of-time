# Checklist pentru lansare și indexare

- [ ] În `src/GardenOfTime.Web/wwwroot/staticwebapp.config.json`, elimină `X-Robots-Tag: noindex, nofollow` din `globalHeaders` și elimină suprascrierea goală de pe ruta `/construction.html`.
- [ ] Înlocuiește rescrierea paginii `/` către `construction.html` cu pagina principală.
- [ ] Creează `sitemap.xml` cu URL-urile de producție ale paginilor existente și ale tuturor articolelor din `articole/articles.json`.
- [ ] Adaugă `robots.txt` care indică URL-ul absolut al sitemap-ului.
- [ ] Adaugă pe site un link către `articole/rss.xml`.
- [ ] După implementare, verifică antetele și URL-urile sitemap-ului, apoi trimite sitemap-ul către motoarele de căutare.
