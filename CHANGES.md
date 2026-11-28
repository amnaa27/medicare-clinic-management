# Changes in v3

Fixes after the project review:

1. **Double booking is blocked in the database** (unique filtered indexes on doctor + start time and patient + start time for Pending and Confirmed appointments). If two people book the same time at the same moment, the second gets a clear message.
2. **CSRF protection:** a global anti-forgery filter validates every POST.
3. **Demo accounts** are created only in Development or when `Seed:DemoData` is true. The real-looking phone number in the seed data was replaced.
4. **Password policy:** at least 8 characters with a capital letter, a small letter and a number.
5. **`IMedicalRecordRepository`** added (Repository pattern for medical records, as the project requirements list) and used by `MedicalService`.
6. **Migrations support:** the app uses migrations when they exist (see README). `Microsoft.EntityFrameworkCore.Design` was added to `MediCare.Web`.
7. **HTTPS redirection and HSTS** enabled.
8. **Only a Confirmed appointment can be marked Completed.**
9. **3 new tests** (complete rules and the unique index). Total: 13 tests.
10. **Docs:** time zone and Seed settings for Azure, README updates.
11. The database name is now `MediCareDbV3`, so the new indexes are created on the first run (the old `MediCareDb` can be deleted).
