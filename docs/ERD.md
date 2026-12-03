# Fiestack database (fiestack.db)

```mermaid
erDiagram
    categories ||--o{ festivals : "classifies"
    regions ||--o{ festivals : "located in"
    festivals ||--o{ saved_festivals : "stamped as"
    festivals ||--o{ festival_sources : "cites"
    festivals ||--o{ festival_photos : "shown with"

    categories {
        INTEGER category_id PK
        TEXT slug UK
        TEXT name UK
        TEXT description
        TEXT icon
        INTEGER sort_order
        TEXT created_at
        TEXT updated_at
    }
    regions {
        INTEGER region_id PK
        TEXT name UK
        INTEGER sort_order
        TEXT created_at
        TEXT updated_at
    }
    festivals {
        INTEGER festival_id PK
        INTEGER category_id FK
        INTEGER region_id FK
        TEXT name
        TEXT city_province
        INTEGER month_no "NULL = movable"
        TEXT date_text
        TEXT history
        TEXT highlights "one per line"
        TEXT why_celebrated
        TEXT overview
        TEXT practical "one per line"
        TEXT did_you_know "one per line"
        TEXT source_note
        TEXT status_note "reason for Limited sources"
        TEXT image_path "first photo, NULL = illustration"
        TEXT source
        TEXT verification_status
        INTEGER sort_order
        TEXT created_at
        TEXT updated_at
    }
    festival_sources {
        INTEGER source_id PK
        INTEGER festival_id FK
        INTEGER sort_order
        TEXT title
        TEXT publisher
        TEXT url
        TEXT created_at
        TEXT updated_at
    }
    festival_photos {
        INTEGER photo_id PK
        INTEGER festival_id FK
        INTEGER sort_order
        TEXT file_name UK
        TEXT caption
        TEXT author
        TEXT license
        TEXT license_url
        TEXT file_page
        TEXT created_at
        TEXT updated_at
    }
    app_meta {
        TEXT meta_key PK
        TEXT meta_value
        TEXT created_at
        TEXT updated_at
    }
    saved_festivals {
        INTEGER saved_id PK
        TEXT visitor_id
        INTEGER festival_id FK
        TEXT saved_at
        TEXT created_at
        TEXT updated_at
    }
```

| Table | Purpose |
|---|---|
| `categories` | The 8 general categories from Appendix A.1, in display order. `icon` is the name of a Lucide icon used on the stamp tile and on illustration tiles. |
| `regions` | The 13 region labels from Appendix A.2 (including "Nationwide"), used by the Region filter chips. |
| `festivals` | One row per festival: the 42 entries of Appendix A. `city_province`, the region and `date_text` are stored exactly as in the appendix. `month_no` comes from A.3 and is `NULL` for movable feasts. Unique per `(category_id, name)`; indexed on category, region and month. `verification_status` is `Sourced` or `Limited sources` once the content upgrade has run. `overview`, `history`, `highlights`, `why_celebrated`, `practical` and `did_you_know` hold the researched article; `source_note` explains a conflict with Appendix A or between sources; `status_note` gives the reason for *Limited sources*; `image_path` mirrors the first photo. `source` is the NCCA/TPB line. |
| `festival_sources` | The sources listed on each summary, in order. `UNIQUE(festival_id, url)`, `ON DELETE CASCADE` from festivals. |
| `festival_photos` | Bundled Wikimedia Commons photos with caption, author, license, license URL and file page, in display order. `file_name` is unique and refers to `wwwroot/img/festivals/`. `ON DELETE CASCADE` from festivals. |
| `app_meta` | Key/value settings. `festival_content_version` records which content upgrade has been applied, so start-up upgrades run once. |
| `saved_festivals` | My Fiesta Passport stamps. `visitor_id` is the value of the long-lived visitor cookie. `UNIQUE(visitor_id, festival_id)` prevents duplicates. Indexed on `(visitor_id, saved_id)`, so loading newest last means pushing them in id order. `ON DELETE CASCADE` from festivals. |

Conventions: `INTEGER PRIMARY KEY AUTOINCREMENT` keys, ISO `yyyy-MM-dd HH:mm:ss` timestamps, `PRAGMA foreign_keys = ON` on every connection, parameterized SQL only, and transactions for the seed, the content upgrade, and every save or remove. There is no admin table, because the Fiestack specification has no admin frame.
