<p align="center"><img src="src/Fiestack/wwwroot/img/logo.svg" width="96" alt="Fiestack logo" /></p>

# Fiestack

*Pile up the fiestas, one tap at a time.*

Fiestack is one of the four apps of **Handaan Suite**. It is a browser for Philippine festivals and festivities. You go from a general category (Religious, Harvest, Holiday & Christmas and so on) to the festivals in that category, then open a festival's summary.

Your browsing history is kept in a **hand-written, node-based stack** (`ScreenStack`), and that stack is what actually drives navigation. Every screen you open is pushed. Back and Exit pop. The page you see is always whatever `Peek()` returns. Saved festivals ("My Fiesta Passport") are kept in a **second hand-written stack**, and that stack is persisted in SQLite.

## Features by frame

| Frame | What you get |
|---|---|
| **General Category** (home) | Eight stamp-style category tiles from Appendix A, a "Happening this month" strip (December 2026 → Giant Lantern Festival, Belenismo sa Tarlac, Simbang Gabi, UP Lantern Parade), and a festival search box |
| **Specific Category** | The festivals in the chosen category, each with its name, location, region, month and date, and its first Wikimedia Commons photo (cropped, with a credit line) or a drawn illustration tile when there is no photo. It also has **Region** and **Month** filter chips (with a *Movable* chip), a name search inside the category, and empty states |
| **Festival Summary** | A full article: title, location, region, date or period, overview, historical background, highlights, why it is celebrated, when and where, "Did you know?", a numbered **Sources** list with links, a source note where sources disagree with Appendix A or each other, and a visible **status** (*Sourced* or *Limited sources*). The poster header shows the festival's photo (with a pinned inset when there are two), each with a credit line, or the drawn illustration when no photo exists. Actions are **Save to Passport**, **Exit / Back**, **Next** and **Previous** |
| **Search results** | Searches every festival by name or place. Case and accents are ignored, so `penafrancia` finds Peñafrancia |
| **My Fiesta Passport** | Your saved festivals as stamps, newest first. You can open a stamp or remove it. Saving the same festival again moves its stamp to the top |
| **Module closed** | Exit from the first screen clears the stack. A *Start again* button opens Fiestack again |
| **Photo credits** (footer link) | Every bundled photo with its festival, caption, author, license link and Wikimedia Commons file page |
| **How it works** (footer link) | A separate learning page that shows your live navigation stack and passport stack. The main frames show only the breadcrumb trail |

Every screen has a breadcrumb trail. It is built by walking the stack, and you can click any earlier level to pop back to it.

## The data structure in brief

`NodeStack<T>` is a singly linked chain of `StackNode<T>`. Each node points to the node **below** it, and the stack keeps only `_top` and `_count`. All of Push, Pop, Peek, IsEmpty, Clear and Count are O(1). Two classes build on it. `ScreenStack` adds `PopTo(level)` and `ReplaceTop`. `PassportStack` adds `Contains`, `Remove` and `PushOrMoveToTop`.

```csharp
public void Push(T item)
{
    ArgumentNullException.ThrowIfNull(item);
    _top = new StackNode<T>(item, _top);
    _count++;
}

public T Pop()
{
    if (_top == null) throw new InvalidOperationException("Cannot pop: the stack is empty.");
    var data = _top.Data;
    _top = _top.Below;
    _count--;
    return data;
}

public T? Peek() => _top?.Data;
```

`Services/Navigator.cs` holds the navigation rules: open, back/exit, breadcrumb jump, next/previous, filter and search. They operate only on the stack. `Controllers/BrowseController.cs` has a single `GET /` that renders `Peek()`. The POST actions change the stack and then redirect back to `/`.

The full explanation is in [docs/DATA_STRUCTURE.md](docs/DATA_STRUCTURE.md).

## Tech stack

- C# / .NET 8, ASP.NET Core MVC with Razor views
- SQLite through `Microsoft.Data.Sqlite` (no EF), parameterized SQL, transactions, `PRAGMA foreign_keys = ON` on every connection
- Plain CSS: one app-specific "fiesta street poster" design system in `fiestack.css` (festival palette with one color per category, banderitas, kiping and sunburst motifs drawn in CSS/SVG). Bricolage Grotesque + Figtree from Google Fonts, Lucide icons
- xUnit for the tests

## How to run

```bash
dotnet run --project src/Fiestack
```

Then open **http://localhost:5102**.

- **Database:** `src/Fiestack/App_Data/fiestack.db`. It is created and seeded with the 42 Appendix A festivals on first run. To use a different file, set `Database:Path` in `appsettings.json` or the `Database__Path` environment variable.
- **Admin:** none. The specification has no admin frame for Fiestack, so there are no admin credentials.

## Tests

```bash
dotnet test
```

There are 46 unit and persistence tests: stack edge cases, navigation restoration, Next/Previous, the filters, saved-festival persistence across a restart, and the researched content (all 42 festivals have an overview, highlights and sources; every bundled photo has a credit; upgrading an existing database is idempotent). An HTTP smoke script also drives the running app. See [docs/TESTING.md](docs/TESTING.md).

## Project structure

```
Fiestack.sln
src/Fiestack/
  Structures/      NodeStack<T>, ScreenStack, PassportStack (hand-written stacks)
  Domain/          Category, Region, Festival, Screen, PassportStamp, FestivalCatalog
  Services/        Navigator (stack-driven navigation rules), FiestaService (SQLite load + passport write-through)
  Data/            FiestackDb (connection, schema, start-up upgrade), Seed (Appendix A dataset),
                   FestivalResearch (researched articles and sources), FestivalPhotos (photo credits), ContentUpgrade
  wwwroot/img/festivals/  Bundled Wikimedia Commons photos
  Infrastructure/  NavigationSession (stack <-> session), Visitor (visitor-id cookie)
  Controllers/     BrowseController, PassportController, ErrorController
  Views/           Browse/*, Passport/*, Shared/*
  wwwroot/         css/fiestack.css, js/site.js, img/logo.svg
tests/Fiestack.Tests/
  StackTests.cs, NavigatorTests.cs, PersistenceTests.cs, ContentTests.cs
docs/
  DATA_STRUCTURE.md, ERD.md, TESTING.md, screenshots/
```

## Assumptions

**Design note:** the guideline suggests one shared "Pasko sa Gabi" palette and font pair for all four apps. At the client's request, each Handaan Suite app now has its own visual identity instead (Fiestack: fiesta street poster, Kadena Fiesta: komiks and teatro poster, Bodega Buena and Pila Buena: sari-sari and palengke signage). The required data structures, features and database rules are unchanged.

- **Festival content is researched and sourced.** The 42 festivals keep the category, region, location and date text from Appendix A exactly. The overview, history, highlights, "why", practical details and "Did you know?" facts come from a research pass over NCCA, tourism, LGU, news and (as a last resort) Wikipedia pages, and every summary lists the sources it used. Festivals with good coverage are marked **Sourced**; eight with thin coverage are marked **Limited sources** with a one-line reason. Where a source disagrees with Appendix A (for example Dalit Festival's September 29 date or the recent March editions of the Paraw Regatta), the Appendix A field stays as the main data and a short **Source note** explains the difference. Every summary still asks readers to confirm details with NCCA or TPB before citing.
- **Content upgrade.** The researched content lives in `Data/FestivalResearch.cs` and `Data/FestivalPhotos.cs`. On start-up, `FiestackDb.EnsureCreated` adds any missing columns (`overview`, `practical`, `did_you_know`, `source_note`, `status_note`), creates `festival_sources`, `festival_photos` and `app_meta`, and `ContentUpgrade` writes the content inside one transaction. The applied version is stored in `app_meta`, so the upgrade runs once and existing databases (including saved passports) are upgraded in place.
- **Month numbers** come from Appendix A.3. For example, Sinulog's "3rd Sunday" is January, Halaran's "1st week" is October, and Paraw Regatta's "3rd Sunday" is February. The A.1 date text is stored unchanged in `date_text`. Moriones, Hinugyaw, Eid'l Fitr, Eid'l Adha and Mawlid have `month_no = NULL` and appear under the **Movable** month chip.
- **Photos come only from Wikimedia Commons** under open licenses (CC0, public domain, CC BY, CC BY-SA). They are bundled in `wwwroot/img/festivals/`, and every photo shows "Photo: author, license via Wikimedia Commons" with the license and file page linked. Festivals without a suitable photo keep the drawn illustration tile. Passport stamps are always drawn.
- **"Exit" vs "Back"** (an open question in the guideline): both pop one screen. Exit on the first screen (Home) clears the stack and shows a "Fiestack is closed / Start again" state.
- **Pop on an empty stack throws** `InvalidOperationException`. `TryPop` returns `false` for callers that prefer that. `Peek()` on an empty stack returns `null`.
- **Next / Previous wrap around** within the festival's category, which is never empty. Previous does not simply Pop: it pops the summary and pushes the previous festival, so Back after any number of Next/Previous presses returns to the list. Next/Previous walk the whole category in Appendix order and ignore any region or month filter on the list.
- **Changing a filter replaces the top Category screen** (Pop + Push) instead of pushing a new screen, so Back returns to the screen before the list. The filter is kept, so going back to the list restores it. Repeating a search replaces the previous Search screen in the same way. Opening the screen that is already on top does not push a duplicate.
- **One navigation stack per visitor.** It is kept in the ASP.NET Core session as an ordered list (bottom → top) and rebuilt by pushing each screen on every request. It is in-memory, so it starts fresh after a server restart. Saved festivals do survive a restart.
- **Passport scope.** Each browser gets a random 32-hex visitor id in a long-lived (1 year), HttpOnly cookie `.Fiestack.Visitor`. `saved_festivals.visitor_id` stores it, so every browser has its own passport. Clearing cookies starts a new, empty passport. There is no login.
- **Re-saving moves the stamp to the top.** It does not create a duplicate (`UNIQUE(visitor_id, festival_id)`). In SQL this is a delete + insert inside one transaction. In memory, `PassportStack.PushOrMoveToTop` does the same.
- **Deep links.** `GET /go/category/{id}` and `GET /go/festival/{id}` push the screen and redirect to `/`. They make links shareable and allow screenshots. On an empty stack, opening a festival pushes Home → Category → Festival, so the trail is complete.
- **Filters use GET** (`/filter?region=&month=&q=`). The values are validated, the change affects only the visitor's own top screen, and it is idempotent. Every state-changing POST is protected by antiforgery.
- The "Happening this month" strip uses the server clock (December 2026 when this was written).

## Photo credits

All 46 festival photos (28 festivals) come from Wikimedia Commons and are bundled in `src/Fiestack/wwwroot/img/festivals/`. The same list is in the app at `/credits`.

| Festival | Photo | Author | License | File page |
|---|---|---|---|---|
| Sinulog | A contingent in costume at the Sinulog street dance, Cebu City (2023). | Jumelito Capilot | [CC BY-SA 4.0](https://creativecommons.org/licenses/by-sa/4.0) | [Commons](https://commons.wikimedia.org/wiki/File:Sinulog_Festival_(2023)_contingents_in_street_dance_01.jpg) |
| Sinulog | Dancers at the Sinulog Festival in Cebu City. | Victor D. Kintanar | [CC BY-SA 4.0](https://creativecommons.org/licenses/by-sa/4.0) | [Commons](https://commons.wikimedia.org/wiki/File:Sinulog_Festival_Dancers_5.jpg) |
| Ati-Atihan | Dancers at the Kalibo Ati-Atihan Festival. | Elisolidum | [CC BY-SA 4.0](https://creativecommons.org/licenses/by-sa/4.0) | [Commons](https://commons.wikimedia.org/wiki/File:Dancers_Kalibo_Ati-Atihan_Festival,_Philippines.jpg) |
| Ati-Atihan | Festival-goers in costume at the Kalibo Ati-Atihan Festival. | Elisolidum | [CC BY-SA 4.0](https://creativecommons.org/licenses/by-sa/4.0) | [Commons](https://commons.wikimedia.org/wiki/File:Festival-Goers_at_the_Kalibo_Ati-Atihan_Festival,_Philippines.jpg) |
| Dinagyang | An Ati dancer-warrior performing at the Dinagyang Festival in Iloilo City. | Bernardo 'Berniemack' Arellano III | [CC BY 3.0](https://creativecommons.org/licenses/by/3.0) | [Commons](https://commons.wikimedia.org/wiki/File:Dinagyang_Festival_Warrior.jpg) |
| Dinagyang | Performers at the Dinagyang Festival in Iloilo City (2026). | Gelo Yap | [CC BY-SA 4.0](https://creativecommons.org/licenses/by-sa/4.0) | [Commons](https://commons.wikimedia.org/wiki/File:Dinagyang_2k26_-_13.jpg) |
| Feast of the Black Nazarene | Devotees during the Traslacion of the Black Nazarene in Manila (2019). | Glendale Lapastora's Pictures (Official) from Pasay City, Philippines | [CC BY-SA 2.0](https://creativecommons.org/licenses/by-sa/2.0) | [Commons](https://commons.wikimedia.org/wiki/File:054_Black_Nazarene_Main_Traslacion_2019_1_(49389261676).jpg) |
| Feast of the Black Nazarene | The Traslacion procession of the Black Nazarene in Manila (2019). | Glendale Lapastora's Pictures (Official) from Pasay City, Philippines | [CC BY-SA 2.0](https://creativecommons.org/licenses/by-sa/2.0) | [Commons](https://commons.wikimedia.org/wiki/File:057_Black_Nazarene_Main_Traslacion_2019_1_(49389462427).jpg) |
| Moriones | A Morion participant in the Moriones Lenten Rites, Marinduque. | EMMAN A. FORONDA | [CC BY-SA 4.0](https://creativecommons.org/licenses/by-sa/4.0) | [Commons](https://commons.wikimedia.org/wiki/File:Moriones_Longinus.jpg) |
| Moriones | Moriones walking in the Lenten rites, Marinduque. | EMMAN A. FORONDA | [CC BY-SA 4.0](https://creativecommons.org/licenses/by-sa/4.0) | [Commons](https://commons.wikimedia.org/wiki/File:The_Moriones_Walk.jpg) |
| Hermosa Festival | Street dancers at the Zamboanga Hermosa Festival. | Zamboanga Tourism | [CC0](http://creativecommons.org/publicdomain/zero/1.0/deed.en) | [Commons](https://commons.wikimedia.org/wiki/File:Street_dancers_performing_at_the_Zamboanga_Hermosa_Festival_in_Zamboanga_City,_Philippines.jpg) |
| Pahiyas | Higantes (giant puppets) in the Pahiyas parade, Lucban, May 15, 2026. | Magicsdcar | [CC BY 4.0](https://creativecommons.org/licenses/by/4.0) | [Commons](https://commons.wikimedia.org/wiki/File:Pahiyas_Festival_Lucban,_Quezon_May_15_2026_Parade_Higantes.jpg) |
| Pahiyas | Pahiyas Festival in Lucban at night, May 15, 2026. | Magicsdcar | [CC BY 4.0](https://creativecommons.org/licenses/by/4.0) | [Commons](https://commons.wikimedia.org/wiki/File:Pahiyas_Festival_Lucban,_Quezon_May_15_2026_Night.jpg) |
| Carabao Festival | Carabaos in the Kneeling Carabao Festival in the poblacion of Pulilan (May 14, 2026). | P1898 | [CC BY 4.0](https://creativecommons.org/licenses/by/4.0) | [Commons](https://commons.wikimedia.org/wiki/File:Kneeling_Carabao_Festival_Pulilan_May_14_2026_Poblacion_02.jpg) |
| Carabao Festival | Carabaos at the Kneeling Carabao Festival, Pulilan (May 14, 2026). | P1898 | [CC BY 4.0](https://creativecommons.org/licenses/by/4.0) | [Commons](https://commons.wikimedia.org/wiki/File:Kneeling_Carabao_Festival_Pulilan_May_14_2026_Poblacion_03.jpg) |
| Tinagba | Tinagba Festival, Iriga City. | Ralff Nestor Nacor | [CC BY-SA 4.0](https://creativecommons.org/licenses/by-sa/4.0) | [Commons](https://commons.wikimedia.org/wiki/File:Tinagba_Festival_2025,_Iriga_City,_Cam_Sur,_May_2025.jpg) |
| Lanzones Festival | Lanzones Festival celebration in Camiguin. | Theglennpalacio | [CC BY-SA 4.0](https://creativecommons.org/licenses/by-sa/4.0/) | [Commons](https://commons.wikimedia.org/wiki/File:Lanzones_Festival_-_Camiguin.jpg) |
| Kadayawan | Street dancing (Indak-Indak sa Kadalanan) at the Kadayawan Festival. | Fpj455 | [CC BY-SA 4.0](https://creativecommons.org/licenses/by-sa/4.0/) | [Commons](https://commons.wikimedia.org/wiki/File:Indak_Boy_Kadayawan_Festival_1.jpg) |
| Kadayawan | A parade performer in a crab-inspired costume at the 2026 Kadayawan Festival. | AWikiPepediaAccount | [CC BY-SA 4.0](https://creativecommons.org/licenses/by-sa/4.0/) | [Commons](https://commons.wikimedia.org/wiki/File:Kadayawan_Festival_2026_Parade_Performer_Wearing_Crab-inspired_Costume.png) |
| Kaamulan | Kaamulan Festival in Malaybalay, Bukidnon, 2016. | Constantine Agustin | [CC BY-SA 2.0](https://creativecommons.org/licenses/by-sa/2.0/) | [Commons](https://commons.wikimedia.org/wiki/File:Kaamulan_Festival_2016.jpg) |
| Kaamulan | A tableau presentation at the Kaamulan Festival. | Theglennpalacio | [CC BY-SA 4.0](https://creativecommons.org/licenses/by-sa/4.0/) | [Commons](https://commons.wikimedia.org/wiki/File:Kaamulan_Festival_-_Tableau_Presentation.jpg) |
| T'nalak Festival | T'boli dancers in the street dancing competition at the T'nalak Festival, Koronadal. | mark navales | [CC BY 2.0](https://creativecommons.org/licenses/by/2.0/) | [Commons](https://commons.wikimedia.org/wiki/File:T%27nalak_Festival_T%27boli.jpg) |
| T'nalak Festival | T'nalak Festival 2015 in Koronadal City, South Cotabato. | Constantine Agustin | [CC BY-SA 2.0](https://creativecommons.org/licenses/by-sa/2.0/) | [Commons](https://commons.wikimedia.org/wiki/File:T%27nalak_Festival_2015_Koronadal_City,_South_Cotabato_(4).jpg) |
| Kalinga Festival | Fashion show at the Bodong Kalinga Festival. | Jophel Botero Ybiosa | [CC BY-SA 4.0](https://creativecommons.org/licenses/by-sa/4.0/) | [Commons](https://commons.wikimedia.org/wiki/File:FASHION_OF_BODONG_KALINGA_FESTIVAL.jpg) |
| Dalit Festival | Dalit Festival in Tangub City, Misamis Occidental. | Theglennpalacio | [CC BY-SA 4.0](https://creativecommons.org/licenses/by-sa/4.0/) | [Commons](https://commons.wikimedia.org/wiki/File:Dalit_Festival.jpg) |
| Panagbenga | Float parade at the 2024 Panagbenga Festival. | Valelo Aldrich | [CC BY-SA 4.0](https://creativecommons.org/licenses/by-sa/4.0/) | [Commons](https://commons.wikimedia.org/wiki/File:Panagbenga_2024.jpg) |
| Panagbenga | Panagbenga Festival, Baguio City. | Markadan | [CC BY-SA 4.0](https://creativecommons.org/licenses/by-sa/4.0/) | [Commons](https://commons.wikimedia.org/wiki/File:Panagbenga_10.jpg) |
| Halaran | Sinadya sa Halaran beauty pageant in Roxas City, December 5, 2010. | Phantomsea2005 | [Public domain](https://creativecommons.org/publicdomain/mark/1.0/) | [Commons](https://commons.wikimedia.org/wiki/File:Roxas_sinadya_sa_halaran_beauty_pageant.jpg) |
| Sandugo | Sandugo sa Bohol Festival street celebration. | Mhlayson | [CC BY-SA 4.0](https://creativecommons.org/licenses/by-sa/4.0/) | [Commons](https://commons.wikimedia.org/wiki/File:Sandugo_sa_Bohol_Festival_2.jpg) |
| Hinugyaw | Performers at the Hinugyaw Festival in Koronadal City (per the file description) | Ceeeejay2727 | [CC BY-SA 4.0](https://creativecommons.org/licenses/by-sa/4.0/) | [Commons](https://commons.wikimedia.org/wiki/File:Rhythm_of_Living_Tradition.jpg) |
| MassKara | MassKara Festival in Bacolod City, October 2022 | Adicolmenares01 | [CC BY-SA 4.0](https://creativecommons.org/licenses/by-sa/4.0/) | [Commons](https://commons.wikimedia.org/wiki/File:Bacolod_City_Masskara_Festival_2022.jpg) |
| MassKara | MassKara Festival, the Festival of Smiles, in Bacolod City | Mhlayson | [CC BY-SA 4.0](https://creativecommons.org/licenses/by-sa/4.0/) | [Commons](https://commons.wikimedia.org/wiki/File:Masskara_Festival_in_Bacolod_(1).jpg) |
| Paraw Regatta | Sinamba sa Regatta, the cultural segment of the Iloilo-Guimaras Paraw Regatta Festival | Mhlayson | [CC BY-SA 4.0](https://creativecommons.org/licenses/by-sa/4.0/) | [Commons](https://commons.wikimedia.org/wiki/File:Sinamba_sa_Regatta_of_Paraw.jpg) |
| Paraw Regatta | A paraw entry in the Paraw Regatta, Iloilo Strait | Renz0903 | [CC BY-SA 4.0](https://creativecommons.org/licenses/by-sa/4.0/) | [Commons](https://commons.wikimedia.org/wiki/File:ParawRegatta_entryNo.3.jpg) |
| Taytay Hamaka | Rizal Avenue, Taytay, during the Hamaka Festival parade, February 18, 2023 | Patrickroque01 | [CC BY-SA 4.0](https://creativecommons.org/licenses/by-sa/4.0/) | [Commons](https://commons.wikimedia.org/wiki/File:Taytay_Rizal_Avenue,_Hamaka_Festival_Parade_(Taytay,_Rizal;_02-18-2023).jpg) |
| Higantes Festival | Higantes of Angono, Rizal | Ralff Nestor Nacor | [CC BY-SA 4.0](https://creativecommons.org/licenses/by-sa/4.0/) | [Commons](https://commons.wikimedia.org/wiki/File:Higantes_of_Angono,_Rizal.jpg) |
| Higantes Festival | Crowds gather under decorations as papier-mache giants parade in Angono | Emman Asuncion Foronda | [CC BY-SA 4.0](https://creativecommons.org/licenses/by-sa/4.0/) | [Commons](https://commons.wikimedia.org/wiki/File:The_Colorful_Spirit_of_Higantes_Festival.jpg) |
| Giant Lantern Festival | Giant lanterns at the 2012 Ligligan Parul, San Fernando, Pampanga | Ramon FVelasquez | [CC BY-SA 3.0](https://creativecommons.org/licenses/by-sa/3.0/) | [Commons](https://commons.wikimedia.org/wiki/File:WV_banner_San_Fernando_Pampanga_giant_Christmas_lanterns.JPG) |
| Giant Lantern Festival | Giant lantern at the 2012 Giant Lantern Festival | Ramon FVelasquez | [CC BY-SA 3.0](https://creativecommons.org/licenses/by-sa/3.0/) | [Commons](https://commons.wikimedia.org/wiki/File:GLFjf1503_02.JPG) |
| Simbang Gabi | Faithful heading to Baclaran Church, Parañaque, at dawn on December 16, 2018 for Simbang Gabi | Avito C. Dalan for the Philippine News Agency | [Public domain (PD-PhilippinesGov)](https://commons.wikimedia.org/wiki/Template:PD-PhilippinesGov/en) | [Commons](https://commons.wikimedia.org/wiki/File:Simbang_Gabi_Baclaran_Church_Dec_16_2018.jpg) |
| Simbang Gabi | Simbang Gabi at the Manila Cathedral, December 20, 2024 | LMP 2001 | [CC BY-SA 4.0](https://creativecommons.org/licenses/by-sa/4.0/) | [Commons](https://commons.wikimedia.org/wiki/File:Manila_Cathedral_Simbang_Gabi_2024-12-20.jpg) |
| UP Lantern Parade | UP Lantern Parade, December 17, 2025 | Kej Andrés (Ryomaandres) | [CC BY-SA 4.0](https://creativecommons.org/licenses/by-sa/4.0/) | [Commons](https://commons.wikimedia.org/wiki/File:UP_Lantern_Parade_1.jpg) |
| UP Lantern Parade | Lantern at the UP Lantern Parade, December 17, 2025 | Kej Andrés (Ryomaandres) | [CC BY-SA 4.0](https://creativecommons.org/licenses/by-sa/4.0/) | [Commons](https://commons.wikimedia.org/wiki/File:UP_Lantern_Parade_5.jpg) |
| Eid'l Fitr | Eid al-Fitr celebration in the Philippines (per the file description; photo dated April 2023) | FroyR | [CC BY-SA 4.0](https://creativecommons.org/licenses/by-sa/4.0/) | [Commons](https://commons.wikimedia.org/wiki/File:Eid_Al_Fitr.jpg) |
| Eid'l Adha | Muslims at prayer during Eid al-Adha, Cebu Province, May 27, 2026 | LadyPinayForever | [CC0 1.0](https://creativecommons.org/publicdomain/zero/1.0/) | [Commons](https://commons.wikimedia.org/wiki/File:Eid_al-Adha_in_Cebu_Province_04.jpg) |
| Eid'l Adha | Women celebrating Eid al-Adha, Cebu Province, May 27, 2026 | LadyPinayForever | [CC0 1.0](https://creativecommons.org/publicdomain/zero/1.0/) | [Commons](https://commons.wikimedia.org/wiki/File:Eid_al-Adha_in_Cebu_Province_05.jpg) |

## Screenshots

| | |
|---|---|
| ![Categories](docs/screenshots/01-categories.png) | ![Specific category](docs/screenshots/02-specific-category.png) |
| ![Festival summary](docs/screenshots/03-festival-summary.png) | ![Limited sources entry](docs/screenshots/04-summary-incomplete.png) |
| ![Passport](docs/screenshots/05-passport-empty.png) | ![How it works](docs/screenshots/06-how-it-works.png) |
| ![Phone summary](docs/screenshots/07-mobile-summary.png) | ![Phone category](docs/screenshots/08-mobile-category.png) |
| ![Passport with stamps](docs/screenshots/09-passport-stamps.png) | ![Phone home](docs/screenshots/10-mobile-home.png) |
| ![Phone passport](docs/screenshots/11-mobile-passport.png) | ![Not found](docs/screenshots/12-not-found.png) |
| ![Module closed](docs/screenshots/13-closed.png) | ![Photo credits](docs/screenshots/14-photo-credits.png) |
| ![Phone credits](docs/screenshots/15-mobile-credits.png) | |
