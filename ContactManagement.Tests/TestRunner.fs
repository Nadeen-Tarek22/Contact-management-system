namespace ContactManagement.Tests

open System

module TestRunner =

    type TestCase = string * (unit -> unit)

    let fail msg = raise (Exception(msg))

    let assertTrue condition msg =
        if not condition then fail msg

    let assertFalse condition msg =
        if condition then fail msg

    let assertEqual expected actual msg =
        if expected <> actual then
            fail (sprintf "%s | Expected: %A, Actual: %A" msg expected actual)

    let assertOk result msg =
        match result with
        | Ok value -> value
        | Error err -> fail (sprintf "%s | Unexpected Error: %A" msg err)

    let assertError result msg =
        match result with
        | Ok value -> fail (sprintf "%s | Expected Error, got Ok: %A" msg value)
        | Error err -> err

    let assertContains (substring: string) (text: string) msg =
        if isNull text || not (text.Contains(substring, StringComparison.OrdinalIgnoreCase)) then
            fail (sprintf "%s | Expected '%s' to contain '%s'" msg text substring)

    let runSuites (suites: (string * TestCase list) list) : int =
        let mutable passed = 0
        let mutable failed = 0

        for (suiteName, cases) in suites do
            printfn "=== %s ===" suiteName
            for (name, fn) in cases do
                try
                    fn ()
                    passed <- passed + 1
                    printfn "  [PASS] %s" name
                with ex ->
                    failed <- failed + 1
                    printfn "  [FAIL] %s -> %s" name ex.Message

        printfn ""
        printfn "Summary: %d passed, %d failed, %d total" passed failed (passed + failed)
        if failed = 0 then 0 else 1
