# Functional requirements

Job Magnet finds jobs on the Latvian market that fit the user's profile, so the user doesn't have to search for them.

- `Authorize`: The user can register and sign in with an email and a password (at least 8 characters), and sign out. All data except registration and sign-in requires authorization.
- `Profile`: The user can fill in and edit a profile: experience, desired roles, skills, languages, education, cities, work mode, minimum salary, and roles to avoid. A first name, at least one past or desired role, and a city or remote work are required.
- `Collect jobs`: The system collects listings from visidarbi.lv, cv.lv, ss.lv and NVA every 2 hours, skips duplicates across sites, and hides listings not seen for 3 days.
- `Match`: The system scores new jobs against each saved profile from 0 to 100 using AI. Each match has a short reason and lists of matched and missing skills. The user's name and email are never sent to the AI.
- `Browse matches`: The user can view matches as an orbit or a table, set a minimum score, and filter by all, favorites, last 24 hours or dismissed. The table can be sorted and paged. New matches appear without reloading the page.
- `Act on a match`: The user can open a match to see its details, mark it as interested, dismiss or restore it, and open the original listing. The app does not apply for jobs on the user's behalf.
- `Job feed status`: The user can see when each source last added jobs and how many it added in the last 24 hours.
- `Avatar`: The user can choose one of 16 avatars.

## Planned

- `Mobile app`: iOS and Android app with the same core features.
- `Notifications`: The user gets a push notification about a new strong match.
- `Delete and export data`: The user can export their data, and delete their profile and matches.

# Non-functional requirements

- `Fast loading`: Pages show their content within 2 seconds on a normal connection. Match lists are loaded in pages of at most 100.
- `Fresh matches`: A saved profile or a new job is picked up for scoring within 5 minutes.
- `Token efficiency`: The same job is scored only once per user. Only jobs that pass a keyword filter go to the AI, at most 20 per user per run, 10 per request, with descriptions cut to 1,500 characters. A job the AI answers without a usable score is tried at most 3 times.
- `No duplicates`: A listing is stored once per source, and the same job posted on several sites is stored once. A user has at most one match per job.
- `Reliability`: If one job site or the AI service fails, the rest of the app keeps working, and the failed step is retried on the next run.
- `Privacy`: Passwords are stored only as hashes. The AI gets only the profile data needed for scoring. Users can see only their own profile and matches.
- `Polite scraping`: The system waits 10 seconds between page requests to a job site and reads at most 10 pages per site per run. NVA is read through its public API, without the delay.
