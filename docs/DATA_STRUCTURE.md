# Fiestack — the Stack, explained

Fiestack uses a **hand-written stack built from linked nodes**. It does not use `System.Collections.Generic.Stack<T>`, and it has no array inside. The same stack class is used twice:

1. **`ScreenStack`** — the navigation history. It drives every screen the visitor sees.
2. **`PassportStack`** — "My Fiesta Passport", the saved festivals, newest first.

## 1. Layout

```
            ScreenStack (Count = 3)

  _top ──► ┌──────────────────────────────┐
           │ Data:  Festival(Sinulog)      │   ← Peek() = the page on screen
           │ Below: ───┐                   │
           └───────────┼──────────────────┘
                       ▼
           ┌──────────────────────────────┐
           │ Data:  Category(Religious,    │
           │        region = Region VII)   │
           │ Below: ───┐                   │
           └───────────┼──────────────────┘
                       ▼
           ┌──────────────────────────────┐
           │ Data:  Home                   │   ← bottom (level 1)
           │ Below: null                   │
           └──────────────────────────────┘
```

```mermaid
flowchart TB
    top([_top]) --> n3["StackNode&lt;Screen&gt;<br/>Festival: Sinulog"]
    n3 -- Below --> n2["StackNode&lt;Screen&gt;<br/>Category: Religious"]
    n2 -- Below --> n1["StackNode&lt;Screen&gt;<br/>Home"]
    n1 -- Below --> nil([null])
```

A `Screen` (in `Domain/Models.cs`) is a small immutable record. It has a `Kind` (Home, Category, Search or Festival) plus the ids and filters that kind needs: `CategoryId`, `FestivalId`, `RegionId`, `Month` and `Query`. Because the record stores the filters, popping back to a list restores the list exactly as you left it.

## 2. Operations

All of these live in `src/Fiestack/Structures/`.

| Operation | Where | What it does | Complexity |
|---|---|---|---|
| `Push(item)` | `NodeStack.Push` | Creates a new node whose `Below` is the old top, makes it the top, then `_count++`. Rejects `null` | O(1) |
| `Pop()` | `NodeStack.Pop` | Removes and returns the top. On an empty stack it **throws `InvalidOperationException`** | O(1) |
| `TryPop(out item)` | `NodeStack.TryPop` | Like Pop, but returns `false` instead of throwing when the stack is empty | O(1) |
| `Peek()` | `NodeStack.Peek` | Returns the top without removing it, or `null` when the stack is empty | O(1) |
| `IsEmpty()` | `NodeStack.IsEmpty` | `_top == null` | O(1) |
| `Clear()` | `NodeStack.Clear` | Sets `_top = null` and `_count = 0`. The unreachable nodes are garbage-collected | O(1) |
| `Count` | `NodeStack.Count` | A stored counter | O(1) |
| `ToArrayTopFirst()` / `ToArrayBottomFirst()` | `NodeStack` | Walks the `Below` links once | O(n) |
| `PopTo(level)` | `ScreenStack.PopTo` | Pops until `Count == level`. Used by breadcrumb clicks | O(k) popped |
| `ReplaceTop(screen)` | `ScreenStack.ReplaceTop` | `Pop()` then `Push()`. Used by Next/Previous, filters and repeated search | O(1) |
| `FromBottomFirst(list)` | `ScreenStack.FromBottomFirst` | Rebuilds a stack by pushing each saved screen in order | O(n) |
| `Remove(festivalId)` | `PassportStack.Remove` | Pops stamps onto a temporary `NodeStack` until the match is found, drops it, then pushes the held stamps back so the order is unchanged | O(n) |
| `PushOrMoveToTop(stamp)` | `PassportStack.PushOrMoveToTop` | `Remove` and then `Push`, so a festival is never in the passport twice | O(n) |

## 3. How the stack drives navigation

The rules are in `src/Fiestack/Services/Navigator.cs`. The HTTP layer is in `src/Fiestack/Controllers/BrowseController.cs`.

- **Render:** `GET /` loads the visitor's stack and switches on `Peek().Kind` to choose the view (Home, Category, Search or Summary). No other page shows browse content.
- **Open (Push):** `POST /open/category/{id}`, `POST /open/festival/{id}` and `POST /search` call `Navigator.OpenCategory`, `OpenFestival` and `Search`. Each one pushes a screen.
- **Back / Exit (Pop):** `POST /back` calls `Navigator.Back`. If more than one screen is on the stack it pops one. If only Home is left it calls `Clear()`, and the module shows "Fiestack is closed".
- **Breadcrumb:** `Navigator.Breadcrumb` walks the stack top → bottom with `ToArrayTopFirst()` and numbers the levels from the bottom. Clicking level *k* posts to `/crumb/{k}`, which runs `PopTo(k)`.
- **Next / Previous:** `Navigator.Step` checks that the top is a Festival, **pops** it, and **pushes** the neighbour in the same category from `FestivalCatalog.Neighbor`, wrapping at the ends. Only the top node changes, so the history below it is never corrupted.
- **Filters:** `Navigator.Filter` checks that the top is a Category and swaps it for a copy with the new region, month or query (`ReplaceTop`). Filtering changes what the current screen shows; it does not open a new screen.

**Per-visitor storage.** `Infrastructure/NavigationSession.cs` saves the stack in the ASP.NET Core session as JSON, as an ordered list from bottom to top (`ToArrayBottomFirst`). On the next request it rebuilds the stack by pushing each screen (`ScreenStack.FromBottomFirst`). Only the list is persisted between requests. All the logic runs on the node stack.

## 4. How the stacks work with SQLite

The navigation stack does not need the database, because it lives for the duration of a visit. The passport stack does:

- **Load at start.** `FiestaService.Load()` reads `saved_festivals ORDER BY saved_id` (oldest first) and pushes each row onto that visitor's `PassportStack`. The newest row is pushed last, so it ends up on top.
- **Write-through on change.** `FiestaService.Save` opens a SQLite transaction (`DELETE` any old row for the visitor and festival, then `INSERT` a new one), commits it, and only then calls `PushOrMoveToTop` on the in-memory stack. `FiestaService.Remove` deletes the row in a transaction and then calls `PassportStack.Remove`. Both run under a lock.
- **Reading** the passport page is `ToArrayTopFirst()`, which gives newest first without any `ORDER BY`.

The festival catalog (`FestivalCatalog`) is loaded from SQLite at start as plain arrays. It does the category, region, month and name filtering for the list screens.

## 5. Walkthrough

| # | User action | Stack operation | Stack (bottom → top) | Screen |
|---|---|---|---|---|
| 1 | Opens Fiestack | `Push(Home)` | Home | Category stamps |
| 2 | Taps *Religious / Patron Saint* | `Push(Category 1)` | Home, Religious | 9 festivals |
| 3 | Taps the *Region VI* chip | `ReplaceTop(Category 1, region VI)` | Home, Religious[VI] | Ati-Atihan, Dinagyang |
| 4 | Taps *Ati-Atihan* (OK) | `Push(Festival 2)` | Home, Religious[VI], Ati-Atihan | Summary |
| 5 | Presses **Next** | `Pop()` → `Push(Festival 3)` | Home, Religious[VI], Dinagyang | Summary |
| 6 | Presses **Save to Passport** | (passport) `PushOrMoveToTop` | unchanged | Summary, "Stamped" |
| 7 | Presses **Back** | `Pop()` | Home, Religious[VI] | The filtered list again |
| 8 | Clicks *Home* in the breadcrumb | `PopTo(1)` | Home | Category stamps |
| 9 | Presses **Exit Fiestack** | `Clear()` → `IsEmpty() == true` | (empty) | "Fiestack is closed" |
| 10 | Presses **Start again** | `Push(Home)` | Home | Category stamps |

The automated tests repeat this sequence (`NavigatorTests`, `PersistenceTests.Navigation_over_seeded_catalog_walks_whole_category_with_next`), and so does the HTTP smoke script. The *How it works* page (footer link) shows the live stacks while you click around.
