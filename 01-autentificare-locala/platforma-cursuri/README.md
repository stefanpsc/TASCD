# Platforma de cursuri (Cursuri)

Platforma de cursuri online a universității de laborator, a treia aplicație alături de Secretariat și Biblioteca din [`../../02-identitate-federata-keycloak/`](../../02-identitate-federata-keycloak/). Este o aplicație ASP.NET Core MVC (.NET 10), cu datele ținute în memorie. Pe branch-ul `keycloak` platforma nu mai are autentificare locală: este al treilea client OIDC (`cursuri`) al realm-ului `universitate` din Keycloak, care se ocupă de parole, de crearea conturilor și de roluri. Aspectul vine din foaia de stil comună `universitate.css`, cu tema `app-cursuri`.

Branch-ul `main` rămâne starea finală a exercițiilor 1-16 din cursul **Tehnologii pentru Asigurarea Securității și Confidențialității Datelor**; branch-ul `keycloak` este exercițiul „Platforma de cursuri trece la Keycloak".

| Exercițiile | Ce adaugă |
|---|---|
| 1-3 | proiectul, tema universității, log-ul cererilor (middleware) |
| 4-5 | catalogul cursurilor (`/Courses`) și serviciul `ICourseCatalog` |
| 6-9 | modelul identității, registrul platformei (`/People`), registrul simulat al secretariatului (`/Secretariat`), aceeași persoană în două contexte |
| 10 | căutarea după numele de utilizator (identificarea) |
| 11-14 | formularul de autentificare cu parolă (păstrată ca hash), cookie-ul de autentificare, pagina „Who am I" (`/Account/Me`), sign-out-ul și paginile care cer autentificare |
| 15 | înregistrarea: conturi create de utilizatori, cu numele și matricolul declarate de ei |
| 16 | rolurile `student`, `profesor`, `administrator` și pagina „Users" (`/Admin/Users`, doar pentru administratori) |
| Keycloak | autentificarea prin Keycloak (OIDC, authorization code + PKCE); fără Register, fără parole, pagina „Users" doar pentru citire |

## Pornire

Cerințe: SDK-ul .NET 10, certificatul de dezvoltare HTTPS (`dotnet dev-certs https --trust`) și Keycloak pornit din `02-identitate-federata-keycloak/deploy` (`docker compose up -d`), cu clientul `cursuri` configurat (vezi [`KEYCLOAK.md`](KEYCLOAK.md)).

Secretul clientului nu stă în niciun fișier din repository, ci în user-secrets. Din folderul `Cursuri`:

```bash
dotnet user-secrets set "Keycloak:ClientSecret" "<secretul din tab-ul Credentials al clientului cursuri>"
```

Apoi, din acest folder:

```bash
dotnet run --project Cursuri --launch-profile https
```

Aplicația ascultă pe https://localhost:7101 (și pe http://localhost:5101, redirecționat spre HTTPS).

## Conturile

Utilizatorii, parolele și rolurile sunt în Keycloak. Platforma păstrează doar conturile ei, fără parole și fără roluri, și le potrivește la autentificare: studenții după matricol (claim-ul `student_id`), personalul după numele de utilizator (`preferred_username`).

| Cont pe platformă | Nume | Matricol | Utilizator Keycloak | Rol (client `cursuri`) |
|---|---|---|---|---|
| `ana.popescu` | Ana Popescu | `S2026001` | `s2026001` | `student` (grupul `studenti`) |
| `mihai.dumitrescu` | Mihai Dumitrescu | `S2026002` | `s2026002` (din importul CSV al Secretariatului) | `student` (grupul `studenti`) |
| `elena.dumitru` | Elena Dumitru | `S2024017` | - (nu există în Keycloak) | - |
| `andreea.vasile` | Andreea Vasile | - | `andreea.vasile` | `profesor` (grupul `profesori`) |
| `victor.neagu` | Victor Neagu | - | - | - |
| `ioana.marin` | Ioana Marin | - | `ioana.marin` | `administrator` |

Cine există în Keycloak, dar nu are cont pe platformă (de exemplu Ioana Stan, `S2026003`), ajunge pe pagina „No platform account" și nu primește sesiune.

Secretariatul este simulat în aceeași aplicație (`InMemorySecretariatRegistry`); toate datele, inclusiv CNP-urile, sunt inventate. Paginile Courses, People și Secretariat cer doar un utilizator autentificat, oricare ar fi rolul lui. Singura pagină protejată pe rol este „Users", cu `[Authorize(Roles = "administrator")]`, unde rolul vine acum din token-ul Keycloak.
