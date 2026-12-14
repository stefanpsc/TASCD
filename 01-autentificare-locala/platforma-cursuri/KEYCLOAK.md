# Platforma de cursuri trece la Keycloak

Configurarea din consola Keycloak, verificările și răspunsurile scrise ale exercițiului. Codul este pe branch-ul `keycloak`; `main` rămâne la starea exercițiului 16.

> Răspunsurile de mai jos sunt o ciornă. Înainte de predare, refă experimentele (secțiunile 5 și 9) și verifică dacă ce scrie aici se potrivește cu ce vezi tu.

## 0. Pregătire

1. Pornește Docker Desktop, apoi, din `02-identitate-federata-keycloak/deploy`:
   ```bash
   docker compose up -d
   ```
   Consola: http://localhost:8080/admin, cont `admin` / `admin`.
2. Dacă realm-ul e proaspăt, refă tutorialul Secretariatului: pornește Secretariatul (`dotnet run --project src/Secretariat.Web` din `02-identitate-federata-keycloak`), intră ca `secretara`, apoi *Import CSV* cu `wwwroot/samples/students.csv`. Așa apar `s2026001` (Ana Popescu, `student_id` = `S2026001`), `s2026003` (Ioana Stan) etc., toți în grupul `studenti`. Lui `s2026001` îi setezi parola (și TOTP-ul), ca în tutorial.
3. Nu modifica clienții `secretariat` și `biblioteca`, nici `deploy/keycloak/realm-universitate.json`. Tot ce faci în consolă se pierde la `docker compose down -v`.

## 1. Clientul `cursuri`

*Clients → Create client*

| Pas | Câmp | Valoare |
|---|---|---|
| General settings | Client type | OpenID Connect |
| | Client ID | `cursuri` |
| | Name | `Cursuri` |
| Capability config | Client authentication | **ON** (client confidențial) |
| | Authorization | OFF |
| | Authentication flow | doar **Standard flow** (debifează *Direct access grants*, pe care wizard-ul îl bifează implicit) |
| | PKCE Method | `S256` |
| Login settings | Valid redirect URIs | `https://localhost:7101/signin-oidc` |
| | Valid post logout redirect URIs | `https://localhost:7101/signout-callback-oidc` |
| | Web origins | `https://localhost:7101` |

Dacă wizard-ul nu are câmpul *PKCE Method*: tab-ul *Advanced → Advanced settings → Proof Key for Code Exchange Code Challenge Method* = `S256` → *Save*.

Apoi: *Clients → cursuri → Client scopes → `cursuri-dedicated` → tab-ul Scope → Full scope allowed* = **OFF**.

Compară câmp cu câmp cu clientul `biblioteca`. Diferențele așteptate: URI-urile (HTTPS, portul 7101), lipsa service account-ului și a back-channel logout-ului.

## 2. Roluri, grupuri, utilizatori

**Rolurile clientului.** *Clients → cursuri → Roles → Create role*:

| Rol | Descriere |
|---|---|
| `student` | Student: follows courses on the platform |
| `profesor` | Teacher: teaches courses on the platform |
| `administrator` | Platform administrator: sees the Users page |

**Studenții.** *Groups → studenti → Role mapping → Assign role → Filter by clients → `cursuri` `student`*. O singură operație: toți studenții creați de Secretariat primesc rolul, fără nicio modificare în codul Secretariatului.

**Profesorii.** *Groups → Create group* `profesori` → *Role mapping → Assign role → cursuri `profesor`*.
*Users → Add user*: `andreea.vasile`, Email `andreea.vasile@universitate.local`, First name `Andreea`, Last name `Vasile`, Email verified ON, *Join groups* → `profesori` → *Create*. Apoi *Credentials → Set password*, cu **Temporary OFF**. Opțional: *Required user actions → Configure OTP*.

**Administratorul.** *Users → Add user*: `ioana.marin`, `ioana.marin@universitate.local`, `Ioana` `Marin`, Email verified ON → *Create* → *Credentials → Set password* (Temporary OFF) → *Role mapping → Assign role → Filter by clients → cursuri `administrator`*. Recomandat: *Required user actions → Configure OTP*.

**Alegerea (rol direct sau grup) și justificarea:** am dat `cursuri:administrator` direct utilizatoarei `ioana.marin`, nu printr-un grup. Este un rol sensibil, deținut de o singură persoană, iar atribuirea nominală se vede chiar pe utilizator și în *Admin events*. Nu poate fi primit pe ascuns, doar pentru că cineva a fost pus într-un grup. *(Alternativa validă: grupul `administratori-cursuri`, dacă se așteaptă mai mulți administratori.)*

## 3. Claim-urile din ID token

*Clients → cursuri → Client scopes → `cursuri-dedicated` → Add mapper → By configuration*:

| Mapper | Setări |
|---|---|
| **User Client Role** | Name `cursuri client roles -> roles`, Client ID `cursuri`, Token Claim Name `roles`, Claim JSON Type `String`, **Multivalued ON**, Add to ID token ON, Add to access token ON, Add to userinfo ON |
| **User Attribute** | Name `student_id`, User Attribute `student_id`, Token Claim Name `student_id`, Claim JSON Type `String`, Add to ID token ON, Add to access token ON, Add to userinfo ON |

`preferred_username` vine din scope-ul implicit `profile`.

Verificare: *Clients → cursuri → Client scopes → Evaluate*. Alegi utilizatorul, apoi *Generated ID token*.

| Utilizator | Așteptat |
|---|---|
| `s2026001` (Ana) | `"preferred_username": "s2026001"`, `"roles": ["student"]`, `"student_id": "S2026001"`. Fără `reader` (Biblioteca) și fără `student` de la Secretariat: dacă apar, *Full scope allowed* este încă ON. |
| `andreea.vasile` | `"roles": ["profesor"]`, fără `student_id` |
| `ioana.marin` | `"roles": ["administrator"]`, fără `student_id` |

## 4. Secretul și pornirea platformei

*Clients → cursuri → Credentials → Client Secret* (copiază-l). Apoi, din `01-autentificare-locala/platforma-cursuri/Cursuri`:

```bash
dotnet user-secrets set "Keycloak:ClientSecret" "<secretul>"
dotnet run --launch-profile https
```

Secretul ajunge în `%APPDATA%\Microsoft\UserSecrets\<UserSecretsId>\secrets.json`, în afara repository-ului. În `appsettings.json` sunt doar `Authority` și `ClientId`. Verificare: `git grep -n ClientSecret` găsește doar codul care citește cheia, nu valoarea.

Dacă browserul mai are un cookie `.AspNetCore.Cookies` de la versiunea cu parole, el nu mai contează: sesiunea folosește acum cookie-ul `cursuri.session`.

## 5. Potrivirea conturilor: cazurile testate

`OnTokenValidated` (în `Program.cs`) caută contul platformei astfel: dacă token-ul are `student_id`, după matricol (`FindByMatricol`), altfel după `preferred_username` (`FindByUsername`). `UserPrincipal.Create(account, token)` construiește sesiunea. Claim-urile platformei (nameidentifier, name, matricol) au issuer-ul `Cursuri`. `sub` și rolurile păstrează issuer-ul token-ului (`http://localhost:8080/realms/universitate`). Rolul nu mai vine din atributul `rol`, care a fost scos din registru.

| Persoana | Ce se întâmplă |
|---|---|
| Ana Popescu (`s2026001`) | `student_id` = `S2026001` → contul `ana.popescu`. „Who am I": nameidentifier `ana.popescu`, name `Ana Popescu`, matricol `S2026001` (toate cu issuer Cursuri); `sub` = UUID-ul din Keycloak și role `student` (issuer = realm-ul). |
| Andreea Vasile | fără `student_id` → `preferred_username` `andreea.vasile` → contul `andreea.vasile`, role `profesor`. |
| Ioana Marin | `ioana.marin` → contul `ioana.marin`, role `administrator`, vede „Users". |
| Ioana Stan (`S2026003`) | Este în Keycloak, are `student_id` și chiar `cursuri:student` (prin grupul `studenti`), dar nu are cont pe platformă → pagina „No platform account", fără sesiune pe platformă. |
| Elena Dumitru (`S2024017`) | Are cont pe platformă, dar nu există în Keycloak: nu trece de formularul Keycloak, deci nu ajunge niciodată la potrivire. Contul ei a rămas orfan. Înmatricularea ei a expirat, așa că Secretariatul nu a creat-o în Keycloak, ceea ce este corect. Contul de pe platformă ar trebui scos de administratori. |

**Decizia pentru „fără cont" (comentată în cod):** nu creăm conturi automat. Platforma nu mai creează conturi (Register a fost scos), iar un cont pe platformă este o decizie administrativă, nu o consecință a faptului că persoana există în Keycloak. Am folosit `HandleResponse()` + `Redirect("/Account/NoAccount")`, nu `context.Fail()`. `Fail` ar fi arătat o eroare generică („An error was encountered while handling the remote login"), pe când pagina explică situația. În ambele variante sesiunea Keycloak rămâne deschisă, de aceea pagina oferă butonul „Sign out of Keycloak": logout la Keycloak cu `client_id` (Keycloak cere confirmare), apoi revenirea pe platformă.

**Limită:** `preferred_username` nu este garantat stabil, pentru că poate fi schimbat în Keycloak. O platformă reală ar salva `sub` în cont la prima potrivire și ar căuta apoi după `sub`.

## 6. Fără Register: identitate afirmată vs. identitate centralizată

*Realm settings → Login → User registration* = OFF. În cod au dispărut acțiunile Register, `IPlatformRegistry.Register`, `MaxAccounts`, `RegisterViewModel`, `Register.cshtml` și butonul din antet; `/Account/Register` răspunde 404.

În exercițiile 15-16, oricine își putea face contul `ana.p` declarând numele „Ana Popescu" și matricolul `S2026001`, iar coloana „Secretariat check" arăta „Matches". Verificarea compara însă doar datele declarate cu registrul, deci dovedea că datele sunt consistente, nu că persoana este Ana. Ioana Marin trebuia să verifice de mână fiecare cont, iar nici ea nu putea ști cine stă la tastatură. Acum contul studentului este creat de Secretariat, din registrul autoritar. Atributul `student_id` poate fi modificat doar de administratori (user profile: edit = admin). Platforma primește un ID token semnat de realm, emis pentru clientul `cursuri`. Keycloak garantează că token-ul vine de la el și că datele lui sunt cele puse de Secretariat. Nu poate garanta că parola și dispozitivul TOTP nu au fost împrumutate sau furate: asta rămâne responsabilitatea studentului.

## 7. Fără parole

Scoase: verificarea parolei, hasher-ul de parole, dicționarul de hash-uri și constructorul care le calcula (inclusiv parola administratorului din configurare), resetarea parolei (registru, `AdminController`, butonul „Reset password"), `LoginViewModel`, `Login.cshtml`. Comanda `git grep` din cerința 7, rulată în folderul `platforma-cursuri`, nu găsește nimic. (Fișierul acesta evită intenționat numele căutate, ca să nu apară el în rezultat. Rulată din rădăcina repository-ului, comanda găsește alte proiecte: Biblioteca din `01-autentificare-locala` și `02-identitate-federata-keycloak/deploy/azure`.)

**Responsabilități de care platforma a scăpat:**
- păstrarea parolelor: algoritmul de hash, salt-ul, numărul de iterații, migrarea hash-urilor vechi;
- politica parolelor (lungime, parole compromise) și formularul de autentificare;
- apărarea împotriva ghicirii parolelor: brute force, credential stuffing, blocarea contului, limitarea încercărilor;
- enumerarea utilizatorilor și atacurile de timing pe formular;
- resetarea parolei: parole temporare, linkuri pe e-mail, afișarea lor o singură dată;
- autentificarea cu doi factori (TOTP);
- crearea conturilor și verificarea e-mailului;
- parola administratorului, citită din configurare.

**Responsabilități care rămân la platformă:**
- păstrarea secretului clientului (user-secrets, apoi un vault în producție);
- configurarea corectă a OIDC: HTTPS în producție (`RequireHttpsMetadata`), PKCE, URI-urile de redirect exacte;
- sesiunea proprie: durata și flag-urile cookie-ului, protecția anti-CSRF pe formularele POST;
- verificarea `returnUrl` (`Url.IsLocalUrl`), ca să nu devină open redirect;
- potrivirea token-ului cu contul, cu toate cazurile ei (fără cont, identificator stabil);
- autorizarea: ce poate face fiecare rol, ce pagini vede orice utilizator autentificat;
- logout-ul complet (cookie + Keycloak);
- reacția la revocarea rolurilor, pentru că sesiunea este doar o copie;
- datele proprii ale platformei: conturile, cursurile.

## 8. Administrarea trece în Keycloak

Din cod au dispărut `SetRole`, `Delete`, lista `Roles`, formularele și mesajele din `TempData`, coloana „Origin" și `Contexts.SelfAsserted`. Pagina „Users" este acum doar pentru citire. Arată conturile platformei și, pentru fiecare cont autentificat de la pornire, rolurile din ultimul token și ora autentificării. Datele vin din singleton-ul `LoginActivity` (`ConcurrentDictionary` cu cheia = numele de utilizator pe platformă), completat în `OnTokenValidated`. `[Authorize(Roles = "administrator")]` a rămas.

**Coloana „Secretariat check" a fost scoasă.** Avea sens când numele și matricolul erau declarate de utilizator. Acum nu mai există date afirmate, iar matricolul studentului este confirmat la fiecare autentificare: vine în token (`student_id`) din Keycloak, unde l-a pus Secretariatul.

Verificare: Ana și Andreea → `/Admin/Users` dă *Access denied* (forbid, cu `AccessDeniedPath` = `/Account/AccessDenied`). Ioana Marin vede pagina. Un vizitator anonim este trimis la formularul Keycloak (challenge).

| Operația | Unde, în consolă | Cine are voie | Unde rămâne urma |
|---|---|---|---|
| Crearea unui cont | *Users → Add user* (studenții: Secretariatul, prin API) | administratorii realm-ului: rolul `realm-management` `manage-users`, plus `service-account-secretariat` | *Realm settings → Events → Admin events*: `CREATE` pe `users`, cu autorul (utilizator sau service account) |
| Schimbarea rolului | *Users → user → Role mapping* sau *Groups → membri / Role mapping* | `manage-users` (pentru grupuri, și `query-groups` / `manage-users`) | Admin events: `CREATE`/`DELETE` pe `users/{id}/role-mappings/clients/...` sau pe `users/{id}/groups/...` |
| Resetarea parolei | *Users → user → Credentials → Reset password* sau acțiunea *Update Password* (trimisă pe e-mail) | `manage-users` | Admin events: `ACTION` pe `users/{id}/reset-password` (fără parola). Cu *Update Password*, utilizatorul își alege singur parola, iar adminul nu o vede niciodată. |
| Ștergerea / dezactivarea contului | *Users → user → Delete*, sau comutatorul *Enabled* din *Details* (reversibil) | `manage-users` | Admin events: `DELETE`, respectiv `UPDATE` pe `users/{id}` |

În exercițiul 16, toate operațiile acestea se făceau din pagina „Users" a platformei. Le putea face oricine avea rolul `administrator` pe platformă, iar urma rămânea doar în log-ul de cereri din consolă (`POST /Admin/SetRole -> 302`) și într-un mesaj `TempData`.

## 9. Copii și originale

Răspuns scris:

> Sesiunea platformei (cookie-ul) conține numai copii. `nameidentifier`, `name` și `matricol` sunt copii ale contului din registrul platformei, iar matricolul este la rândul lui o copie a registrului Secretariatului. `sub` și `roles` sunt copii ale ID token-ului, iar token-ul este el însuși o copie, făcută la autentificare, a datelor din Keycloak. Pentru rolul Anei, autoritar este Keycloak: apartenența ei la grupul `studenti`, căruia i-am dat `cursuri:student`. Atributul `rol` din registrul platformei a devenit o a doua sursă, care se poate contrazice cu prima, așa că l-am scos. Rolul nu mai trebuie păstrat pe platformă. Cookie-ul este o fotografie făcută la autentificare: platforma nu reîmprospătează token-ul și nu mai întreabă Keycloak până la următoarea autentificare. Ca în exercițiul 16, schimbarea „ajunge în sesiune la următoarea autentificare". Diferența este că acum schimbarea se face într-un singur loc și ajunge în toate aplicațiile realm-ului.

**Experimentul 1.** Ana este autentificată. *Groups → studenti → Members → Leave* pentru `s2026001`.
- Reîncarci „Who am I": vezi tot `role student`, pentru că cookie-ul nu s-a schimbat.
- Log out, apoi Log in: token-ul nou nu mai are `roles`, iar în „Who am I" și în antet nu mai apare niciun rol. Ana are în continuare cont și vede paginile care cer doar autentificare.
- Pui la loc `s2026001` în `studenti`.

**Experimentul 2.** Ioana Marin are pagina „Users" deschisă. *Users → ioana.marin → Role mapping → Unassign* `cursuri:administrator`.
- Reîncarci „Users": o vede în continuare, pentru că rolul este în cookie. Cu `SlidingExpiration`, cookie-ul se prelungește la fiecare cerere, deci o administratoare activă își păstrează rolul oricât timp lucrează.
- Log out, apoi Log in: `/Admin/Users` dă *Access denied*.
- Îi dai rolul înapoi.

Ca revocarea să ajungă mai repede: cookie mai scurt, verificarea periodică a token-ului cu refresh token (ca `TokenRefresher` din `Universitate.Shared`) sau back-channel logout.
