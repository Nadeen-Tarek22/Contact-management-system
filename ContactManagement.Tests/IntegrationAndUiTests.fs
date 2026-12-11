namespace ContactManagement.Tests

open ContactManagement.Data
open ContactManagement.Services.ContactController

open ContactManagement.Tests.TestRunner

module IntegrationAndUiTests =

    let controllerTests : TestCase list =
        [
            "Full controller workflow: Add -> Search -> Edit -> Refresh -> Delete", fun () ->
                let s0 = initState ContactRepository.contacts
                assertEqual 5 (List.length s0.DisplayedContacts) "Initial displayed contacts"

                let s1, addMsg =
                    executeCommand (Add("Youssef", "01088887777", "youssef@mail.com")) s0
                    |> fun r -> assertOk r "Controller add"
                assertContains "Youssef" addMsg "Add message"
                assertEqual 6 (Map.count s1.Contacts) "Count after add"

                let s2, searchMsg =
                    searchContacts ByName "yous" s1
                    |> fun r -> assertOk r "Controller search"
                assertContains "1 matching" searchMsg "Search count message"
                assertEqual 1 (List.length s2.DisplayedContacts) "Filtered grid count"

                let addedId = fst (List.head s2.DisplayedContacts)
                let s3, _ =
                    executeCommand (Edit(addedId, "Youssef Ali", "", "youssef.ali@mail.com")) s2
                    |> fun r -> assertOk r "Controller edit"
                assertEqual "Youssef Ali" (Map.find addedId s3.Contacts).Name "Edited name"
                assertEqual None s3.ActiveFilter "Edit should reset active filter"

                let s4, _ =
                    searchContacts ByPhone "0108888" s3
                    |> fun r -> assertOk r "Controller phone search"
                assertEqual 1 (List.length s4.DisplayedContacts) "Phone search count"

                let s5, refreshMsg = refreshContacts s4
                assertContains "all 6" refreshMsg "Refresh message"
                assertEqual None s5.ActiveFilter "Refresh clears active filter"
                assertEqual 6 (List.length s5.DisplayedContacts) "Refresh restores all contacts"

                let s6, _ =
                    executeCommand (Delete addedId) s5
                    |> fun r -> assertOk r "Controller delete"
                assertEqual 5 (Map.count s6.Contacts) "Count back to 5 after delete"

            "formatErrors formats single and multi-line errors cleanly", fun () ->
                assertEqual "Single error" (formatErrors [ "Single error" ]) "Single error formatting"
                let multi = formatErrors [ "Err 1"; "Err 2" ]
                assertContains "• Err 1" multi "First bullet"
                assertContains "• Err 2" multi "Second bullet"
        ]

    