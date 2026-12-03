<p align="center"><img src="src/Fiestack/wwwroot/img/logo.svg" width="96" alt="Fiestack logo" /></p>

# Fiestack

*Pile up the fiestas, one tap at a time.*

Fiestack is one of the four apps of **Handaan Suite**. It is a browser for Philippine festivals and festivities. You go from a general category (Religious, Harvest, Holiday & Christmas and so on) to the festivals in that category, then open a festival's summary.

Your browsing history is kept in a **hand-written, node-based stack** (`ScreenStack`), and that stack is what actually drives navigation. Every screen you open is pushed. Back and Exit pop. The page you see is always whatever `Peek()` returns. Saved festivals ("My Fiesta Passport") are kept in a **second hand-written stack**, and that stack is persisted in SQLite.

## Features by frame

| Frame | What you get |
|---|---|
| **General Category** (home) | Eight stamp-style category tiles from Appendix A, a "Happening this month" strip (December 2026 → Giant Lantern Festival, Belenismo sa Tarlac, Simbang Gabi, UP Lantern Parade), and a festival search box |
| **Specific Category** | The festivals in the chosen category, each with its name, location, region, month and date, and its first Wikimedia Commons photo or a drawn illustration tile when there is no photo. It also has **Region** and **Month** filter chips (with a *Movable* chip), a name search inside the category, and empty states |
| **Festival Summary** | A full article: title, location, region, date or period, overview, historical background, highlights, why it is celebrated, when and where, "Did you know?". The poster header shows the festival's photo (with a pinned inset when there are two), or the drawn illustration when no photo exists. Actions are **Save to Passport**, **Exit / Back**, **Next** and **Previous** |
| **Search results** | Searches every festival by name or place. Case and accents are ignored, so `penafrancia` finds Peñafrancia |
| **My Fiesta Passport** | Your saved festivals as stamps, newest first. You can open a stamp or remove it. Saving the same festival again moves its stamp to the top |
| **Module closed** | Exit from the first screen clears the stack. A *Start again* button opens Fiestack again |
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
                   FestivalResearch (researched articles and sources), FestivalPhotos (photo list), ContentUpgrade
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
- **Photos** come from Wikimedia Commons and from photos supplied by the client. They are bundled in `wwwroot/img/festivals/`, and credits are not shown in the app. Festivals without a suitable photo keep the drawn illustration tile. Passport stamps are always drawn.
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

## Photos

Festival photos are bundled in `src/Fiestack/wwwroot/img/festivals/`. Photo credits and source lists are not shown in the app.

## Screenshots

| | |
|---|---|
| ![Categories](docs/screenshots/01-categories.png) | ![Specific category](docs/screenshots/02-specific-category.png) |
| ![Festival summary](docs/screenshots/03-festival-summary.png) | ![Limited sources entry](docs/screenshots/04-summary-incomplete.png) |
| ![Passport](docs/screenshots/05-passport-empty.png) | ![How it works](docs/screenshots/06-how-it-works.png) |
| ![Phone summary](docs/screenshots/07-mobile-summary.png) | ![Phone category](docs/screenshots/08-mobile-category.png) |
| ![Passport with stamps](docs/screenshots/09-passport-stamps.png) | ![Phone home](docs/screenshots/10-mobile-home.png) |
| ![Phone passport](docs/screenshots/11-mobile-passport.png) | ![Not found](docs/screenshots/12-not-found.png) |
| ![Module closed](docs/screenshots/13-closed.png) | |
