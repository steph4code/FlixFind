# FlixFind

Free site that recommends shows and films from around the world, with where each streams for you.

## Stack
- **Web** (`web/`): React 19, Vite, TypeScript, Tailwind. Icons: lucide-react.
- **UI components:** shadcn/ui, in `web/src/components/ui`. Add one with `npx shadcn@latest add <name>`, then restyle it to match `docs/design-spec.md`. Use no other component library.
- **API** (`api/FlixFind.Api`): .NET, ASP.NET Core, EF Core, Postgres. Title data lives in the `catalog` schema.

## Commands
- Start the database (from the repo root): `docker compose up -d`
- Web (from `web/`): `npm run dev`, `npm run lint`, `npm test` (the test script isn't set up yet)
- API (from `api/FlixFind.Api`): `dotnet run`, `dotnet test`
- Import (from `api/FlixFind.Import`): `dotnet run -- [--limit N]` (in PowerShell, set `$env:DOTNET_ENVIRONMENT = "Development"` first)
- New migration (from `api/FlixFind.Api`): `dotnet ef migrations add <Name>`, then `dotnet ef database update`

## Database rules
- Change the schema only through EF Core migrations. Never edit the database by hand.
- EF Core code lives in `api/FlixFind.Api/Data/`: the DbContext, one configuration class per entity, and the migrations. 

## Design and copy
- Before building or changing any UI, read `docs/design-spec.md`.
- Use the Tailwind color tokens (ink, marigold, haze…), never raw hex values. The tokens are defined in the theme in `web/src/index.css`.
- Write copy in sentence case: plain and friendly. Buttons say what they do ("Save list", not "Submit"). No ALL CAPS and no arrows in buttons.

## Accessibility (required)
Goal: people using a keyboard, a screen reader, or a phone must be able to use everything. The standard is WCAG 2.2 AA. For every UI change:
- **Use the right element.** Buttons are `<button>`, links are `<a>`. Never make a clickable `<div>` or `<span>`.
- **Label every form field.** Each input has a real `<label>` connected to it. A placeholder is not a label.
- **Make touch targets big enough.** Anything tappable is at least 44 × 44 px.
- **Show keyboard focus.** Whatever has focus must have a visible outline. Never remove it without a replacement.
- **Work with the keyboard alone.** Everything usable with a mouse is also usable with Tab, Enter and Space.
- **Respect reduced motion.** Skip or tone down animations when the user's device asks for it (`prefers-reduced-motion`).
- **Keep text readable.** Use the design tokens for color so contrast stays high.

## Data
All three sources are free for non-commercial use only. Don't add ads or paid features, or turn the site into a business, without checking each license first. Each source also has its own credit rule:
- **TMDB** (titles, posters, descriptions): show the TMDB logo and "This product uses the TMDB API but is not endorsed or certified by TMDB." in the site footer or an About page.
- **JustWatch** (where to watch, supplied through TMDB): show "Streaming data from JustWatch" wherever that data appears.
- **IMDb** (ratings): show "Information courtesy of IMDb (https://www.imdb.com). Used with permission." with a link to imdb.com, wherever ratings appear.

## Where things live
- `docs/design-spec.md`: screens, components, copy
- `docs/schema.sql`: table reference (pairings, moods, countries…)
