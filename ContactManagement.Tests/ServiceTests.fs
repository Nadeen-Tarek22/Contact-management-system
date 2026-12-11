namespace ContactManagement.Tests

open ContactManagement.Models
open ContactManagement.Data
open ContactManagement.Services
open ContactManagement.Tests.TestRunner

module ServiceTests =

    let validationTests : TestCase list =
        [
            "Valid contact passes validation", fun () ->
                let c = { Id = 1; Name = "Sara"; Phone = "01012345678"; Email = "sara@gmail.com" }
                assertTrue (Validation.validateContact c) "Expected contact to be valid"

            "International and hyphenated phone passes validation", fun () ->
                assertTrue (Validation.isValidPhone "+20 101-234-5678") "Expected formatted international phone to pass"

            "Invalid phone numbers are rejected", fun () ->
                assertFalse (Validation.isValidPhone "12345") "Too few digits should fail"
                assertFalse (Validation.isValidPhone "01012abc678") "Letters in phone should fail"
                assertFalse (Validation.isValidPhone "010+1234567") "Plus in middle should fail"
                assertFalse (Validation.isValidPhone null) "Null phone should fail"

            "Invalid email addresses are rejected", fun () ->
                assertFalse (Validation.isValidEmail "not-an-email") "Missing @ should fail"
                assertFalse (Validation.isValidEmail "user@domain") "Missing TLD dot should fail"
                assertFalse (Validation.isValidEmail "user@domain.") "Trailing dot should fail"
                assertFalse (Validation.isValidEmail "user@@domain.com") "Double @ should fail"
                assertFalse (Validation.isValidEmail "user name@domain.com") "Spaces should fail"
                assertFalse (Validation.isValidEmail null) "Null email should fail"

            "Multi-field validation returns specific errors for every bad field", fun () ->
                let bad = { Id = 1; Name = "  "; Phone = "abc"; Email = "bad" }
                let errors = Validation.validateContactWithErrors bad
                assertEqual 3 (List.length errors) "Should report 3 field errors"
        ]

    let addContactTests : TestCase list =
        [
            "Add valid contact trims fields, increments ID, and keeps original Map immutable", fun () ->
                let initial = ContactRepository.contacts
                let updated =
                    AddContact.addContact initial "  Omar  " " 01555555555 " " omar@test.com "
                    |> fun r -> assertOk r "Add valid contact"

                assertEqual 5 (Map.count initial) "Original Map should remain unchanged"
                assertEqual 6 (Map.count updated) "Updated Map should have 6 contacts"
                let added = Map.find 6 updated
                assertEqual "Omar" added.Name "Name should be trimmed"
                assertEqual "01555555555" added.Phone "Phone should be trimmed"
                assertEqual "omar@test.com" added.Email "Email should be trimmed"

            "Add to empty Map assigns ID 1", fun () ->
                let updated =
                    AddContact.addContact Map.empty "Ali" "01099998888" "ali@example.com"
                    |> fun r -> assertOk r "Add to empty map"

                assertTrue (Map.containsKey 1 updated) "First contact should have ID 1"

            "Add after gap uses max existing ID + 1", fun () ->
                let sparse =
                    Map.ofList
                        [
                            (1, { Id = 1; Name = "A"; Phone = "01011111111"; Email = "a@b.com" })
                            (10, { Id = 10; Name = "B"; Phone = "01022222222"; Email = "b@c.com" })
                        ]
                let updated =
                    AddContact.addContact sparse "C" "01033333333" "c@d.com"
                    |> fun r -> assertOk r "Add to sparse map"

                assertTrue (Map.containsKey 11 updated) "Next ID should be 11"

            "Duplicate phone number is rejected even with formatting differences", fun () ->
                let errs =
                    AddContact.addContact ContactRepository.contacts "Duplicate" "010-1234-5678" "dup@test.com"
                    |> fun r -> assertError r "Duplicate phone"

                assertContains "already exists" (List.head errs) "Should explain duplicate phone"

            "Null inputs return validation Error instead of throwing", fun () ->
                let errs =
                    AddContact.addContact ContactRepository.contacts null null null
                    |> fun r -> assertError r "Null inputs"

                assertEqual 3 (List.length errs) "Should return 3 validation errors"
        ]

    let searchContactTests : TestCase list =
        [
            "Search by name is case-insensitive and supports partial matches", fun () ->
                let matches =
                    SearchContact.searchByName ContactRepository.contacts "  nad "
                    |> fun r -> assertOk r "Search partial name"

                assertEqual 2 (List.length matches) "Should match Nadeen and Nada"

            "Search by name with empty or null input returns Error", fun () ->
                assertError (SearchContact.searchByName ContactRepository.contacts "   ") "Empty name" |> ignore
                assertError (SearchContact.searchByName ContactRepository.contacts null) "Null name" |> ignore

            "Search by name not found returns descriptive Error", fun () ->
                let errs = assertError (SearchContact.searchByName ContactRepository.contacts "Ziad") "Missing name"
                assertContains "Ziad" (List.head errs) "Error should mention query"

            "Search by phone supports exact and partial matches", fun () ->
                let exact =
                    SearchContact.searchByPhone ContactRepository.contacts " 01200756912 "
                    |> fun r -> assertOk r "Search exact phone"
                assertEqual 1 (List.length exact) "Should match Rawan"
                assertEqual "Rawan" (snd (List.head exact)).Name "Matched contact should be Rawan"

                let partial =
                    SearchContact.searchByPhone ContactRepository.contacts "0123456"
                    |> fun r -> assertOk r "Search partial phone"
                assertEqual 3 (List.length partial) "Should match Nadeen, Nada, and Hend"

                let formattedQuery =
                    SearchContact.searchByPhone ContactRepository.contacts "010-1234"
                    |> fun r -> assertOk r "Search hyphenated phone"
                assertEqual 1 (List.length formattedQuery) "Hyphenated query should match Nadeen"
                assertEqual "Nadeen" (snd (List.head formattedQuery)).Name "Matched contact should be Nadeen"

            "Search by phone rejects non-phone characters", fun () ->
                let errs = assertError (SearchContact.searchByPhone ContactRepository.contacts "abc") "Invalid phone query"
                assertContains "digits" (List.head errs) "Should mention valid phone characters"

            "Higher-order searchByPredicate accepts custom first-class functions", fun () ->
                let gmailUsers =
                    SearchContact.searchByPredicate
                        (fun c -> c.Email.EndsWith("@gmail.com"))
                        "No gmail users."
                        ContactRepository.contacts
                    |> fun r -> assertOk r "Predicate search"

                assertEqual 5 (List.length gmailUsers) "All 5 seed contacts use gmail"
        ]

    let editContactTests : TestCase list =
        [
            "Edit updates specified fields, preserves blank fields, and keeps original Map immutable", fun () ->
                let initial = ContactRepository.contacts
                let updated =
                    EditContact.editContact initial 1 "Nadeen Tarek" "" "nadeen.new@gmail.com"
                    |> fun r -> assertOk r "Edit contact 1"

                assertEqual "Nadeen" (Map.find 1 initial).Name "Original record must stay immutable"
                let edited = Map.find 1 updated
                assertEqual "Nadeen Tarek" edited.Name "Name should update"
                assertEqual "01012345678" edited.Phone "Blank phone should preserve existing phone"
                assertEqual "nadeen.new@gmail.com" edited.Email "Email should update"

            "Edit rejects non-existent contact ID", fun () ->
                let errs = assertError (EditContact.editContact ContactRepository.contacts 999 "Test" "" "") "Missing ID"
                assertContains "not found" (List.head errs) "Should report contact not found"

            "Edit rejects no-op changes", fun () ->
                let errs = assertError (EditContact.editContact ContactRepository.contacts 1 "" "" "") "No changes"
                assertContains "No changes" (List.head errs) "Should report no changes"

            "Edit rejects invalid email and duplicate phone of another contact", fun () ->
                let badEmail = assertError (EditContact.editContact ContactRepository.contacts 1 "" "" "bad-email") "Bad email"
                assertContains "Email" (List.head badEmail) "Should report email error"

                let dupPhone = assertError (EditContact.editContact ContactRepository.contacts 1 "" "01198765432" "") "Dup phone"
                assertContains "Another contact" (List.head dupPhone) "Should report duplicate phone"
        ]

    let deleteContactTests : TestCase list =
        [
            "Delete removes contact and leaves original Map immutable", fun () ->
                let initial = ContactRepository.contacts
                let updated =
                    DeleteContact.deleteContact initial 2
                    |> fun r -> assertOk r "Delete contact 2"

                assertTrue (Map.containsKey 2 initial) "Original Map should still contain ID 2"
                assertFalse (Map.containsKey 2 updated) "Updated Map should not contain ID 2"
                assertEqual 4 (Map.count updated) "Updated Map should have 4 contacts"

            "Delete non-existent or already-deleted contact returns Error", fun () ->
                let errs = assertError (DeleteContact.deleteContact ContactRepository.contacts 99) "Missing delete ID"
                assertContains "not found" (List.head errs) "Should report contact not found"
        ]
