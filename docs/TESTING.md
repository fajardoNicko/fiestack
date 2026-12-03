# Fiestack testing results (2026-12-03)

## Unit and persistence tests (`dotnet test`)

**46 passed, 0 failed, 0 skipped.**

### `ScreenStackTests` (11)
New_stack_is_empty_with_null_peek · Push_then_pop_is_last_in_first_out · Peek_returns_top_without_removing_it · Pop_on_empty_stack_throws_and_TryPop_returns_false · Pop_after_emptying_still_throws_and_stack_stays_usable · Clear_empties_the_stack · Traversal_returns_top_first_and_bottom_first · FromBottomFirst_rebuilds_the_same_stack_by_pushing · PopTo_keeps_requested_number_of_levels · ReplaceTop_swaps_only_the_top_screen · Push_null_is_rejected

### `PassportStackTests` (4)
Saved_stamps_are_listed_newest_first · Remove_from_middle_keeps_order_of_the_rest · Remove_missing_returns_null_and_changes_nothing · Resaving_moves_the_stamp_to_the_top_without_duplicates

### `NavigatorTests` (16)
Drill_down_pushes_home_category_and_summary · Back_restores_previous_screens_in_reverse_order_and_exit_from_home_closes · Next_moves_within_the_same_category_and_wraps_around · Previous_moves_backwards_and_wraps_to_last · Next_never_leaves_the_category_and_back_after_next_returns_to_the_list · Next_on_a_non_summary_screen_is_rejected_and_stack_untouched · Single_festival_category_next_returns_same_festival · Breadcrumb_is_built_from_the_stack_bottom_to_top · Jumping_to_a_breadcrumb_level_pops_everything_above_it · Opening_a_festival_on_an_empty_stack_builds_a_full_path · Opening_the_same_screen_twice_does_not_duplicate_it · Unknown_ids_are_rejected · Filter_replaces_the_category_screen_instead_of_pushing · Search_pushes_once_and_replaces_previous_search · Category_region_and_month_filters_select_matching_festivals · Search_by_name_ignores_case_and_accents

### `PersistenceTests` (11): temporary SQLite file; "restart" = a new `FiestaService` over the same file
Seed_loads_the_42_appendix_festivals_into_8_categories_and_13_regions · Seed_preserves_location_region_and_date_text_exactly · Movable_feasts_have_no_month_and_every_festival_shows_verification · Month_and_region_counts_match_appendix_A2_and_A3 · Saved_festivals_survive_restart_newest_first · Resaving_moves_to_top_without_duplicates_and_survives_restart · Removing_a_stamp_persists · Passports_are_kept_separately_per_visitor · Invalid_visitor_or_festival_is_rejected · Ensure_created_twice_does_not_duplicate_seed · Navigation_over_seeded_catalog_walks_whole_category_with_next

### `ContentTests` (4)
All_42_festivals_have_overview_highlights_and_sources · Research_text_has_no_em_dashes_and_keeps_appendix_fields · Photo_credits_exist_for_every_bundled_photo · Upgrade_of_an_existing_database_is_idempotent

## HTTP smoke test (`smoke_fiestack.py`, against the running app on port 5102)

Result:

```
NAV OK
PASSPORT OK (verified after restart)
```

What it covers:

- **Home:** category stamps with counts, the December 2026 "Happening this month" strip, and a breadcrumb trail showing `Home`. Main frames are checked to make sure they show no stack internals (`Count =` or `Peek()`).
- **Category drill-down:** the trail becomes Home › Religious / Patron Saint. Region filter (2 of 9), region + month, the *Movable* month chip (Moriones), accent-insensitive name filter (`pena` → Peñafrancia), the empty filter state, and rejection of an unknown region. Filters replace the top screen instead of pushing a new one.
- **Summary:** the full article (overview, history, highlights, why, when and where, sources), the NCCA/TPB confirm line, the "Sourced" status, a source note and a photo credit line. Next and Previous including wrap-around both ways (Sinulog ↔ Hermosa Festival). Back restores the filtered list. A thin-coverage entry (Kabkaban) shows "Limited sources" with its reason and the drawn illustration. The `/credits` page and its footer link are checked.
- **Breadcrumb** pop to level 1. Next on a non-summary screen is rejected with a friendly message.
- **Search:** pushes once and later searches replace it. Shows the empty state, accent-insensitive search, opening a result (trail Home › Search “…” › Peñafrancia), and rejects a blank search.
- **Exit** from Home clears the stack, shows "Fiestack is closed", and the closed state lasts until *Start again*.
- **Deep links** `/go/...`. 404 for unknown ids and unknown pages. The How it works page shows the live stack. A POST without an antiforgery token is rejected with 400.
- **Passport:** the visitor cookie is issued; save, save more, re-save moves to top, the nav count, remove, removing twice, saving an unknown festival, and isolation from a second visitor. Opening a stamp after Exit reopens the module with the full trail.
- **Restart:** the app is stopped and started again on the same `fiestack.db` without `-Fresh`. The passport order is still newest first, and the navigation stack starts fresh (it is session-scoped).

## Screenshots

Captured with headless Edge against the smoke database. They are in `docs/screenshots/`. The phone shots were taken at 500 px, the smallest window headless Edge renders; the CSS breakpoints go down to 360 px.
