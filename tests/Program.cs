using System.Reflection;

// A small test runner. Every public static method in a class ending in "Tests" is a test.
var failed = 0;
var passed = 0;
foreach (var test in Assembly.GetExecutingAssembly().GetTypes()
    .Where(type => type.Name.EndsWith("Tests", StringComparison.Ordinal))
    .SelectMany(type => type.GetMethods(BindingFlags.Public | BindingFlags.Static | BindingFlags.DeclaredOnly)))
{
    try
    {
        if (test.Invoke(null, null) is Task task)
        {
            await task;
        }

        passed++;
    }
    catch (Exception ex)
    {
        failed++;
        Console.WriteLine($"FAILED {test.DeclaringType!.Name}.{test.Name}\n  {(ex as TargetInvocationException)?.InnerException?.Message ?? ex.Message}\n");
    }
}

Console.WriteLine($"{passed} passed, {failed} failed.");
return failed == 0 ? 0 : 1;
