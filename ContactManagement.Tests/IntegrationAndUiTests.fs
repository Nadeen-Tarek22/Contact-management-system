namespace ContactManagement.Tests

open ContactManagement.Data
open ContactManagement.Services.ContactController
open ContactManagement.UI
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

    let uiTests : TestCase list =
        [
            "UI loads seed contacts with no selection and empty fields", fun () ->
                use form = new MainForm(false)
                assertEqual 5 form.GridRowCount "Initial grid rows"
                assertEqual None form.SelectedContactId "No contact initially selected"
                assertEqual "" form.NameInput "Name input initially empty"
                assertFalse form.LastIsError "Initial load should not be error"

            "UI Add creates contact, refreshes grid, and clears fields", fun () ->
                use form = new MainForm(false)
                form.NameInput <- "Mariam"
                form.PhoneInput <- "01122334455"
                form.EmailInput <- "mariam@gmail.com"
                form.TriggerAdd()

                assertFalse form.LastIsError "Add should succeed"
                assertEqual 6 form.GridRowCount "Grid should refresh to 6 rows"
                assertEqual "" form.NameInput "Name field should clear after add"
                assertEqual "" form.PhoneInput "Phone field should clear after add"
                assertEqual "" form.EmailInput "Email field should clear after add"
                assertEqual None form.SelectedContactId "Selection should remain None"

            "UI Add invalid contact shows error and preserves input fields", fun () ->
                use form = new MainForm(false)
                form.NameInput <- ""
                form.PhoneInput <- "bad"
                form.EmailInput <- "invalid"
                form.TriggerAdd()

                assertTrue form.LastIsError "Invalid add should set error state"
                assertContains "Name cannot be empty" form.LastStatusMessage "Name error shown"
                assertContains "Phone" form.LastStatusMessage "Phone error shown"
                assertContains "Email" form.LastStatusMessage "Email error shown"
                assertEqual "bad" form.PhoneInput "Failed add should keep input so user can fix it"
                assertEqual 5 form.GridRowCount "Grid count unchanged on error"

            "UI Search by Name/Phone and Refresh work end-to-end", fun () ->
                use form = new MainForm(false)
                form.SearchByPhoneSelected <- false
                form.SearchInput <- "Nad"
                form.TriggerSearch()

                assertFalse form.LastIsError "Search should succeed"
                assertEqual 2 form.GridRowCount "Should show Nadeen and Nada"

                form.SearchByPhoneSelected <- true
                form.SearchInput <- "01200756912"
                form.TriggerSearch()
                assertEqual 1 form.GridRowCount "Should show Rawan"

                form.TriggerRefresh()
                assertFalse form.LastIsError "Refresh should succeed"
                assertEqual "" form.SearchInput "Refresh clears search input"
                assertEqual 5 form.GridRowCount "Refresh restores all 5 rows"

            "UI Search not found shows error message", fun () ->
                use form = new MainForm(false)
                form.SearchByPhoneSelected <- false
                form.SearchInput <- "NonExistentPerson"
                form.TriggerSearch()

                assertTrue form.LastIsError "Missing search should flag error"
                assertContains "No contact found" form.LastStatusMessage "Not found message shown"

            "UI Update and Delete require selection, then succeed when selected, and Clear Fields resets", fun () ->
                use form = new MainForm(false)

                form.TriggerUpdate()
                assertTrue form.LastIsError "Update without selection should error"
                assertContains "select a contact" form.LastStatusMessage "Missing selection error"

                form.TriggerDelete()
                assertTrue form.LastIsError "Delete without selection should error"
                assertContains "select a contact" form.LastStatusMessage "Missing selection error"

                assertTrue (form.SelectContactById(2)) "Selecting contact #2 should succeed"
                assertEqual (Some 2) form.SelectedContactId "Selected ID should be 2"
                assertEqual "Habiba" form.NameInput "Name field populated from selected row"

                form.TriggerClear()
                assertEqual None form.SelectedContactId "Clear Fields should clear selection"
                assertEqual "" form.NameInput "Clear Fields should clear Name"
                assertEqual "" form.PhoneInput "Clear Fields should clear Phone"
                assertEqual "" form.EmailInput "Clear Fields should clear Email"

                assertTrue (form.SelectContactById(2)) "Re-select contact #2"
                form.NameInput <- "Habiba Updated"
                form.TriggerUpdate()
                assertFalse form.LastIsError "Update should succeed"
                assertEqual "Habiba Updated" (Map.find 2 form.CurrentState.Contacts).Name "Contact updated in state"
                assertEqual "" form.NameInput "Update clears fields"

                assertTrue (form.SelectContactById(2)) "Select updated contact #2 for delete"
                form.TriggerDelete()
                assertFalse form.LastIsError "Delete should succeed"
                assertEqual 4 form.GridRowCount "Grid refreshed to 4 rows after delete"
                assertFalse (Map.containsKey 2 form.CurrentState.Contacts) "Contact #2 removed"
        ]
