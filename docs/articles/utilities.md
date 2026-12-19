# Utilities

Everything that doesn't fit under [Claims](claims-and-identity.md) or [Hashing](hashing.md) — the day-to-day helpers most consumers reach for.

## Compare

Deep object comparison that returns a list of differences, with optional sort-order tolerance for collections.

```csharp
var diffs = obj1.Compare(obj2);
foreach (var diff in diffs) Console.WriteLine(diff.Message);

var ignoreOrder = list1.Compare(list2, CompareExtensions.CompareMode.IgnoreSortOrder);
```

Public instance fields and properties are compared; static members are not.

> Since 1.18, a record, struct or other value with its own `Equals` is compared wherever it appears. Before, it was skipped when an equal value had been compared earlier, so a difference in it could go unreported. Static members are no longer read either; for two objects of the same type they always held the same value.

> Since 1.18, two `DateTime` values are compared exactly: a difference below one second, down to a single tick, is reported, and so is a different `Kind` with the same clock time. Before, both compared as equal. The message shows both values in round-trip (`O`) format.

## ManagedTimer

Async timer with interval correction (so drift doesn't accumulate), skip detection (knows when an iteration ran late), and rich events for state changes.

```csharp
var timer = new ManagedTimer(
    TimeSpan.FromSeconds(5),
    async iteration => { /* your work */ },
    autoStart: true);

timer.BeforeExecuteEvent += (s, e) => { if (ShouldSkip()) e.Cancel = true; };
timer.AfterExecuteEvent  += (s, e) => { if (e.Exception != null) Log(e.Exception); };
timer.StateChangedEvent  += (s, e) => Console.WriteLine(e.State);

timer.Stop();
```

States: `Stopped`, `Started`, `Waiting`, `Executing`.

`Start()` and `Stop()` are safe in any order: `Stop()` can be called before `Start()`, more than once, and after the timer has ended. A `Start()` after a `Stop()` first waits for what was left of the interval, so the callback never runs earlier than it was due.

An exception thrown by the callback is passed to `AfterExecuteEvent` in `e.Exception`, and the timer keeps running. An exception thrown by an event handler is passed to `AfterExecuteEvent` the same way, and stops the timer.

The interval must be larger than zero.

> Since 1.18, a zero interval passed to the constructor, and a zero or negative one set through `Interval`, throws `ArgumentOutOfRangeException`. Before, such a timer executed once and then never waited again.

## DateTime and duration

```csharp
DateTime.UtcNow.ToLocalDateString();    // "2026-06-08"
DateTime.UtcNow.ToLocalTimeString();    // "14:30:00"

someDate.ToDurationString();            // "3 hours ago"
someDate.ToDurationString(new DurationOptions
{
    StringOptions = DurationStringOptionsExtensions.Get(Language.Sv)
});                                      // "3 timmar sedan"

TimeSpan.FromMinutes(45).ToTimeSpanString();   // "45 minutes"
```

### Display time zone

`ToLocalDateString`, `ToLocalTimeString` and `ToLocalDateTimeString` show the time in `DisplayTimeZone.Current`. It defaults to the server's own zone, so they behave like `ToLocalTime()` until a host sets it.

A host that runs in UTC, for example on Azure App Service, sets it once at startup so its users see their own clock:

```csharp
DisplayTimeZone.Current = TimeZoneInfo.FindSystemTimeZoneById("Europe/Stockholm");

new DateTime(2026, 11, 17, 13, 0, 0, DateTimeKind.Utc).ToLocalTimeString("HH:mm");   // "14:00"
someUtcValue.ToDisplayTime();   // the DateTime itself, converted to the display zone
DisplayTimeZone.Today;          // today's date in the display zone, for day boundaries
DisplayTimeZone.Now;            // instead of DateTime.Now in views
```

Only what is shown is converted: do not change the server's time zone instead, because stored values and the server's clock depend on it. A value of kind `Unspecified` is read as UTC, the same as `ToLocalTime()` reads it. Relative times (`ToDurationString`) compare in UTC and are not affected.

## Enumerable

```csharp
items.TakeRandom();              // one random element
items.RandomOrder();             // shuffled enumeration
items.TakeAllButFirst();         // tail
items.TakeAllButLast();          // init
items.TakeChunks(10);            // groups of 10

EnumerableExtensions.IsNullOrEmpty(items);   // null-safe
EnumerableExtensions.EmptyIfNull(items);     // never null
```

Async equivalents in `Tharga.Toolkit`:

```csharp
var picked = await asyncEnumerable.TakeRandomAsync();
await foreach (var x in asyncEnumerable.RandomOrderAsync()) { /* ... */ }
```

## Luhn

Compute and validate Luhn check digits — works on `string`, `int`, `long`, and `IList<int>`:

```csharp
"7992739871".CheckDigit();           // "3"
"7992739871".AppendCheckDigit();     // "79927398713"
"79927398713".HasValidCheckDigit();  // true

36155.CheckDigit();                  // 0
```

## OrgNo (Swedish organization number)

```csharp
if ("556123-4567".TryParseOrgNo(out var orgNo))
    Console.WriteLine(orgNo);   // "556123-4567" (normalized)
```

## Byte size

```csharp
((long)1536).ToReadableByteSize();                 // "1.5 KB"
((long)1536).ToReadableByteSize(decimalPlaces: 1); // "1.5 KB"
```

## Collections

```csharp
// Two-level concurrent dictionary
var dict = new ConcurrentTwoLevelDictionary<string, string, int>();
var (before, after) = dict.AddOrUpdate("users", "alice", 42);

// Observable concurrent dictionary (raises INotifyCollectionChanged)
var observable = new ObservableConcurrentDictionary<string, int>();
observable.CollectionChanged += (s, e) => { /* react */ };
observable.Add("key", 1);
observable.TryAdd("key", 2);   // false, the key exists
```

> Since 1.18, `ObservableConcurrentDictionary` follows the `IDictionary` contract: `Add` throws `ArgumentException` when the key exists (use `TryAdd` to add only when it is missing), and `Remove(KeyValuePair)` removes only when the value matches too. Setting the indexer for a new key raises `Add` with `Count` and `Keys` changes; for an existing key it raises `Replace` with the old value. Before, `Add` ignored an existing key, `Remove(KeyValuePair)` removed by key alone, and the indexer always raised `Replace` with the key as the old item.

## SemaphoreExecutor — key-based concurrency

Same key → sequential. Different keys → concurrent. Useful when you need per-user or per-tenant serialization without a global lock.

```csharp
var executor = new SemaphoreExecutor<string>();
var result = await executor.ExecuteAsync("user-123", async () =>
{
    // only one operation per "user-123" runs at a time
    return await ProcessAsync();
});
```

Share one executor instance (for example register it as a singleton) between the callers that must be serialized. The lock is not reentrant: calling the same executor with the same key from inside its own action waits forever.

> Since 1.18, each executor has its own locks. Before, every `SemaphoreExecutor<TKey>` with the same `TKey` shared them, so unrelated executors blocked each other and a call from one into another deadlocked. Code that created a new executor per call and relied on that sharing has to keep one instance instead.

## Smart Enum

```csharp
public class Color : Enumeration
{
    public static readonly Color Red  = new(1, "Red");
    public static readonly Color Blue = new(2, "Blue");
    private Color(int id, string name) : base(id, name) { }
}

var all = Enumeration.GetAll<Color>();
```

## Exception data

Fluent helpers for attaching context to thrown exceptions:

```csharp
throw new InvalidOperationException("save failed")
    .AddData("userId", 123)
    .AddData("action", "save");

// Later, when handling:
var data = ex.ToDictionary();
```

## URI (Tharga.Toolkit only)

```csharp
var uri = new Uri("https://example.com/path?page=1&sort=name");
var clean  = uri.RemoveQuery();           // https://example.com/path
var values = uri.GetQueryValue("sort");   // ["name"]
```
