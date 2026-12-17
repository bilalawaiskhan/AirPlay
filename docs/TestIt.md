# Test AirPlay

Extract the delivery ZIP locally. Double-click **RunDemo.cmd**. Keep it open. Visit https://localhost:7264/login in separate browser profiles for Student, Player2 and Admin. Stop with Ctrl+C and Y. Reopen from the same folder to retain data. Extract a separate copy for a fresh database. Keep demo access local and use fictional details.

This PC has .NET 10, SQL Server LocalDB and sqlcmd. If needed, trust the local development certificate with `dotnet dev-certs https --trust`.

## Verify storage

In PowerShell inside the extracted folder run this before and after saving and again after restarting.

```powershell
sqlcmd -S "(localdb)\MSSQLLocalDB" -E -b -d (Get-Content .\DemoDatabase.txt) -i .\Inspect.sql -W
```

Alternatively connect SSMS to **(localdb)\MSSQLLocalDB** using Windows authentication. Select the database named in DemoDatabase.txt, open Inspect.sql and press F5. Booking times display in PKT. Raw timestamps are UTC. Expand Tables to inspect individual records. Uploaded PNGs live under web/App_Data.

## Manual checks

Try each invalid value separately. Expect a disabled option or refusal and unchanged stored data. Correct it, save and reload. More contains secondary tabs.

| Screen | Invalid input or action | Successful check |
|---|---|---|
| Profile | Blank name, department or degree, 121 characters in any, bio over 500 | Save short values. Inspect AspNetUsers. |
| Preferences | Semester 0 or 17, skill 4, unknown sport, position or day, hour 24 or 1.5 | Try semester 4, skill 2, Mon and 15, 16. |
| Picture | HTTP link or invalid PNG | Save a small RGB PNG or HTTPS URL. |
| Sports | Blank name, comma in name, zero duration, minimum above maximum, two sides of five with maximum nine | Set maximum ten and positive duration. |
| Facilities | Blank name, close before open, slots below ten minutes, zero capacity, window 366 days, notice longer than window | Save a named venue with defaults. |
| Calendar | Past, closed, maintenance, too little notice or beyond advance window | Choose an open future hour. |
| Booking | Two profiles submit the same North slot. Winner tries simultaneous South slot. Exceed daily or active limits. | Only one active booking for the contested slot. |
| Approval | Book South. Try organizing while pending. Admin rejects without reason. | Approve instead. Pending already holds the slot. |
| Move and cancel | Reschedule to occupied time or cancel another student's booking | Original remains. Move to open time as Admin then cancel with reason. Check released slots. |
| Matches | Blank title, required above capacity, capacity above venue or sport limit, second game on same booking | One valid game per confirmed reservation. |
| Privacy | Create private game. Invite Player2. Check Player3 discovery and chat. | Only invited Player2 can accept that invitation. Joined players can chat. |
| Capacity | Duplicate join or join full roster | No extra joined seat. Free a place and check waitlist offer. Use concurrency tests for larger rosters. |
| Teams | Blank name, member limit 1 or 101, non-captain approval | Accept Falcons invitation as Student. Inspect Seats. |
| Chat | Blank or 1,001 characters | Short message appears in Posts. |
| Recommendations | Negative admin weight, duplicate vote | Helpful, undo, dismiss, reload and restore. Inspect Ratings. |
| Results | Upcoming game or score -1-2 | As Student enter 3-2 on Yesterday’s game. Correct attendance. Inspect Games and Seats. |
| Support | Blank subject, details or reply, other student viewing case | Submit, reply as Admin and close. Check Tickets. |
| Announcements | Empty title | Publish to students. Check Bulletins and Inbox after worker runs. |
| Players | Nonnumeric registration, missing reason or past restriction expiry | Pause booking, restore, suspend Player3, verify blocked login and reactivate. |
| Reports and Audit | Student tries admin navigation | Admin filters dates, compares Excel with Bookings and checks logged decisions. |

## Automated validation

TestCases.txt lists all 136 cases. Extract Source.zip and open PowerShell at its root. Run all tests, then optionally replace LastPlace with a method name to isolate one. Separate databases preserve your demo.

```powershell
$env:PATH="$env:LOCALAPPDATA\AirPlaySDK10;$env:PATH"
dotnet test -c Release -m:1 --logger "console;verbosity=detailed"
dotnet test -c Release --no-build --filter "FullyQualifiedName~LastPlace"
```

See [browser checks](Validation.md) and the [guided demo](Demonstration.md). Real Google and SMTP require credentials.
