# Fiestack — database (fiestack.db)

```mermaid
erDiagram
    categories ||--o{ festivals : "classifies"
    regions ||--o{ festivals : "located in"
    festivals ||--o{ saved_festivals : "stamped as"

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
        TEXT image_path "NULL = illustration"
        TEXT source
        TEXT verification_status
        INTEGER sort_order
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
| `festivals` | One row per festival: the 42 entries of Appendix A. `city_province`, the region and `date_text` are stored exactly as in the appendix. `month_no` comes from A.3 and is `NULL` for movable feasts. Unique per `(category_id, name)`; indexed on category, region and month. `verification_status` is either `Pending verification` or `Incomplete — needs verification`. `source` is the NCCA/TPB line. |
| `saved_festivals` | My Fiesta Passport stamps. `visitor_id` is the value of the long-lived visitor cookie. `UNIQUE(visitor_id, festival_id)` prevents duplicates. Indexed on `(visitor_id, saved_id)`, so loading newest last means pushing them in id order. `ON DELETE CASCADE` from festivals. |

Conventions: `INTEGER PRIMARY KEY AUTOINCREMENT` keys, ISO `yyyy-MM-dd HH:mm:ss` timestamps, `PRAGMA foreign_keys = ON` on every connection, parameterized SQL only, and transactions for the seed and for every save or remove. There is no admin table, because the Fiestack specification has no admin frame.
