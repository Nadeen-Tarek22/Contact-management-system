namespace ContactManagement.UI

open System
open System.Drawing
open System.Windows.Forms
open ContactManagement.Data
open ContactManagement.Models
open ContactManagement.Services
open ContactManagement.Services.ContactController

/// Main Windows Forms window for managing contacts.
type MainForm(interactive: bool) as this =
    inherit Form()

    let mutable state = initState ContactRepository.contacts
    let mutable selectedContactId : int option = None
    let mutable isBindingGrid = false
    let mutable lastStatusMessage = ""
    let mutable lastIsError = false

    // Header controls
    let lblTitle = new Label()
    let lblCount = new Label()

    // Search controls
    let grpSearch = new GroupBox()
    let lblSearch = new Label()
    let txtSearch = new TextBox()
    let cmbSearchMode = new ComboBox()
    let btnSearch = new Button()
    let btnRefresh = new Button()

    // Details / Input controls
    let grpDetails = new GroupBox()
    let lblSelectedMode = new Label()
    let lblName = new Label()
    let txtName = new TextBox()
    let lblPhone = new Label()
    let txtPhone = new TextBox()
    let lblEmail = new Label()
    let txtEmail = new TextBox()

    let btnAdd = new Button()
    let btnUpdate = new Button()
    let btnDelete = new Button()
    let btnClear = new Button()

    // Contacts Grid
    let grpContacts = new GroupBox()
    let dgvContacts = new DataGridView()

    // Status / Error banner
    let pnlStatus = new Panel()
    let lblStatus = new Label()

    let setStatus (isError: bool) (message: string) =
        lastStatusMessage <- message
        lastIsError <- isError
        lblStatus.Text <- message
        if isError then
            pnlStatus.BackColor <- Color.FromArgb(253, 237, 237)
            lblStatus.ForeColor <- Color.FromArgb(169, 36, 36)
        else
            pnlStatus.BackColor <- Color.FromArgb(232, 245, 233)
            lblStatus.ForeColor <- Color.FromArgb(27, 94, 32)

    let showError (title: string) (errors: string list) =
        let formatted = formatErrors errors
        setStatus true formatted
        if interactive then
            MessageBox.Show(this, formatted, title, MessageBoxButtons.OK, MessageBoxIcon.Error)
            |> ignore

    let updateCountBadge () =
        let total = Map.count state.Contacts
        let shown = List.length state.DisplayedContacts
        lblCount.Text <-
            if shown = total then
                sprintf "Total Contacts: %d" total
            else
                sprintf "Showing %d of %d Contacts" shown total

    let updateModeLabel () =
        match selectedContactId with
        | None ->
            lblSelectedMode.Text <- "Mode: New Contact (enter details below to Add)"
            lblSelectedMode.ForeColor <- Color.FromArgb(55, 71, 79)
        | Some id ->
            lblSelectedMode.Text <- sprintf "Mode: Selected Contact #%d (Edit or Delete)" id
            lblSelectedMode.ForeColor <- Color.FromArgb(13, 71, 161)

    let bindGrid () =
        isBindingGrid <- true
        try
            dgvContacts.Rows.Clear()
            for (_, contact) in state.DisplayedContacts do
                dgvContacts.Rows.Add(
                    box contact.Id,
                    box contact.Name,
                    box contact.Phone,
                    box contact.Email
                )
                |> ignore
            dgvContacts.ClearSelection()
        finally
            isBindingGrid <- false
        updateCountBadge ()

    let clearFieldsInternal (updateStatusMsg: bool) =
        selectedContactId <- None
        txtName.Clear()
        txtPhone.Clear()
        txtEmail.Clear()
        isBindingGrid <- true
        try
            dgvContacts.ClearSelection()
        finally
            isBindingGrid <- false
        updateModeLabel ()
        if updateStatusMsg then
            setStatus false "Input fields cleared."
        if txtName.CanFocus then
            txtName.Focus() |> ignore

    let populateFromSelectedRow () =
        if not isBindingGrid && dgvContacts.SelectedRows.Count > 0 then
            let row = dgvContacts.SelectedRows.[0]
            if not row.IsNewRow && not (isNull row.Cells.[0].Value) then
                let id = Convert.ToInt32(row.Cells.[0].Value)
                match Map.tryFind id state.Contacts with
                | Some contact ->
                    selectedContactId <- Some contact.Id
                    txtName.Text <- contact.Name
                    txtPhone.Text <- contact.Phone
                    txtEmail.Text <- contact.Email
                    updateModeLabel ()
                | None -> ()

    let handleAdd () =
        let cmd = Add(txtName.Text, txtPhone.Text, txtEmail.Text)
        match executeCommand cmd state with
        | Ok (newState, message) ->
            state <- newState
            txtSearch.Clear()
            bindGrid ()
            clearFieldsInternal false
            setStatus false message
        | Error errors ->
            showError "Add Contact Failed" errors

    let handleUpdate () =
        match selectedContactId with
        | None ->
            showError "No Contact Selected" [ "Please select a contact from the list before updating." ]
        | Some id ->
            let cmd = Edit(id, txtName.Text, txtPhone.Text, txtEmail.Text)
            match executeCommand cmd state with
            | Ok (newState, message) ->
                state <- newState
                txtSearch.Clear()
                bindGrid ()
                clearFieldsInternal false
                setStatus false message
            | Error errors ->
                showError "Update Contact Failed" errors

    let handleDelete () =
        match selectedContactId with
        | None ->
            showError "No Contact Selected" [ "Please select a contact from the list before deleting." ]
        | Some id ->
            let contactName =
                match Map.tryFind id state.Contacts with
                | Some c -> c.Name
                | None -> sprintf "#%d" id

            let confirmed =
                if not interactive then
                    true
                else
                    let prompt = sprintf "Are you sure you want to delete contact #%d (%s)?" id contactName
                    MessageBox.Show(this, prompt, "Confirm Delete", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) = DialogResult.Yes

            if not confirmed then
                setStatus false "Delete cancelled."
            else
                match executeCommand (Delete id) state with
                | Ok (newState, message) ->
                    state <- newState
                    txtSearch.Clear()
                    bindGrid ()
                    clearFieldsInternal false
                    setStatus false message
                | Error errors ->
                    showError "Delete Contact Failed" errors

    let handleSearch () =
        let mode =
            if cmbSearchMode.SelectedIndex = 1 then ByPhone else ByName

        match searchContacts mode txtSearch.Text state with
        | Ok (newState, message) ->
            state <- newState
            bindGrid ()
            clearFieldsInternal false
            setStatus false message
        | Error errors ->
            showError "Search Failed" errors

    let handleRefresh () =
        let refreshedState, message = refreshContacts state
        state <- refreshedState
        txtSearch.Clear()
        bindGrid ()
        clearFieldsInternal false
        setStatus false message

    let styleButton (btn: Button) (text: string) (backColor: Color) (foreColor: Color) (bounds: Rectangle) =
        btn.Text <- text
        btn.BackColor <- backColor
        btn.ForeColor <- foreColor
        btn.FlatStyle <- FlatStyle.Flat
        btn.FlatAppearance.BorderSize <- 0
        btn.Font <- new Font("Segoe UI", 9.5f, FontStyle.Bold)
        btn.Cursor <- Cursors.Hand
        btn.Bounds <- bounds

    let configureLayout () =
        this.Text <- "Contact Management System"
        this.Size <- Size(940, 650)
        this.MinimumSize <- Size(860, 580)
        this.StartPosition <- FormStartPosition.CenterScreen
        this.Font <- new Font("Segoe UI", 9.5f)
        this.BackColor <- Color.FromArgb(245, 247, 250)

        // Header
        lblTitle.Text <- "Contact Management System"
        lblTitle.Font <- new Font("Segoe UI", 15.0f, FontStyle.Bold)
        lblTitle.ForeColor <- Color.FromArgb(30, 41, 59)
        lblTitle.AutoSize <- true
        lblTitle.Location <- Point(20, 14)

        lblCount.Font <- new Font("Segoe UI", 10.0f, FontStyle.Bold)
        lblCount.ForeColor <- Color.FromArgb(25, 118, 210)
        lblCount.AutoSize <- true
        lblCount.Anchor <- AnchorStyles.Top ||| AnchorStyles.Right
        lblCount.Location <- Point(720, 20)

        // Search GroupBox
        grpSearch.Text <- "Search Contacts"
        grpSearch.Font <- new Font("Segoe UI", 9.5f, FontStyle.Bold)
        grpSearch.ForeColor <- Color.FromArgb(51, 65, 85)
        grpSearch.Bounds <- Rectangle(20, 52, 884, 68)
        grpSearch.Anchor <- AnchorStyles.Top ||| AnchorStyles.Left ||| AnchorStyles.Right

        lblSearch.Text <- "Query:"
        lblSearch.Font <- new Font("Segoe UI", 9.5f)
        lblSearch.AutoSize <- true
        lblSearch.Location <- Point(14, 31)

        txtSearch.Font <- new Font("Segoe UI", 9.5f)
        txtSearch.PlaceholderText <- "Enter name or phone number..."
        txtSearch.Bounds <- Rectangle(72, 27, 340, 26)
        txtSearch.Anchor <- AnchorStyles.Top ||| AnchorStyles.Left ||| AnchorStyles.Right

        cmbSearchMode.DropDownStyle <- ComboBoxStyle.DropDownList
        cmbSearchMode.Font <- new Font("Segoe UI", 9.5f)
        cmbSearchMode.Items.AddRange([| box "By Name"; box "By Phone" |])
        cmbSearchMode.SelectedIndex <- 0
        cmbSearchMode.Bounds <- Rectangle(424, 27, 130, 26)
        cmbSearchMode.Anchor <- AnchorStyles.Top ||| AnchorStyles.Right

        styleButton btnSearch "Search" (Color.FromArgb(25, 118, 210)) Color.White (Rectangle(568, 25, 120, 30))
        btnSearch.Anchor <- AnchorStyles.Top ||| AnchorStyles.Right

        styleButton btnRefresh "Refresh / All" (Color.FromArgb(71, 85, 105)) Color.White (Rectangle(698, 25, 168, 30))
        btnRefresh.Anchor <- AnchorStyles.Top ||| AnchorStyles.Right

        grpSearch.Controls.AddRange(
            [|
                lblSearch :> Control
                txtSearch :> Control
                cmbSearchMode :> Control
                btnSearch :> Control
                btnRefresh :> Control
            |]
        )

        // Details GroupBox
        grpDetails.Text <- "Contact Details"
        grpDetails.Font <- new Font("Segoe UI", 9.5f, FontStyle.Bold)
        grpDetails.ForeColor <- Color.FromArgb(51, 65, 85)
        grpDetails.Bounds <- Rectangle(20, 128, 884, 156)
        grpDetails.Anchor <- AnchorStyles.Top ||| AnchorStyles.Left ||| AnchorStyles.Right

        lblSelectedMode.Font <- new Font("Segoe UI", 9.0f, FontStyle.Italic)
        lblSelectedMode.AutoSize <- true
        lblSelectedMode.Location <- Point(14, 24)

        lblName.Text <- "Name:"
        lblName.Font <- new Font("Segoe UI", 9.5f)
        lblName.AutoSize <- true
        lblName.Location <- Point(14, 56)

        txtName.Font <- new Font("Segoe UI", 9.5f)
        txtName.PlaceholderText <- "Full name"
        txtName.Bounds <- Rectangle(72, 52, 210, 26)

        lblPhone.Text <- "Phone:"
        lblPhone.Font <- new Font("Segoe UI", 9.5f)
        lblPhone.AutoSize <- true
        lblPhone.Location <- Point(300, 56)

        txtPhone.Font <- new Font("Segoe UI", 9.5f)
        txtPhone.PlaceholderText <- "e.g. 01012345678"
        txtPhone.Bounds <- Rectangle(356, 52, 200, 26)

        lblEmail.Text <- "Email:"
        lblEmail.Font <- new Font("Segoe UI", 9.5f)
        lblEmail.AutoSize <- true
        lblEmail.Location <- Point(574, 56)

        txtEmail.Font <- new Font("Segoe UI", 9.5f)
        txtEmail.PlaceholderText <- "e.g. user@example.com"
        txtEmail.Bounds <- Rectangle(626, 52, 240, 26)
        txtEmail.Anchor <- AnchorStyles.Top ||| AnchorStyles.Left ||| AnchorStyles.Right

        styleButton btnAdd "Add Contact" (Color.FromArgb(46, 125, 50)) Color.White (Rectangle(14, 100, 155, 34))
        styleButton btnUpdate "Update Contact" (Color.FromArgb(2, 132, 199)) Color.White (Rectangle(181, 100, 155, 34))
        styleButton btnDelete "Delete Contact" (Color.FromArgb(198, 40, 40)) Color.White (Rectangle(348, 100, 155, 34))
        styleButton btnClear "Clear Fields" (Color.FromArgb(100, 116, 139)) Color.White (Rectangle(515, 100, 155, 34))

        grpDetails.Controls.AddRange(
            [|
                lblSelectedMode :> Control
                lblName :> Control
                txtName :> Control
                lblPhone :> Control
                txtPhone :> Control
                lblEmail :> Control
                txtEmail :> Control
                btnAdd :> Control
                btnUpdate :> Control
                btnDelete :> Control
                btnClear :> Control
            |]
        )

        // Contacts Grid GroupBox
        grpContacts.Text <- "Contacts List (Click a row to edit or delete)"
        grpContacts.Font <- new Font("Segoe UI", 9.5f, FontStyle.Bold)
        grpContacts.ForeColor <- Color.FromArgb(51, 65, 85)
        grpContacts.Bounds <- Rectangle(20, 294, 884, 242)
        grpContacts.Anchor <- AnchorStyles.Top ||| AnchorStyles.Bottom ||| AnchorStyles.Left ||| AnchorStyles.Right

        dgvContacts.Dock <- DockStyle.Fill
        dgvContacts.BackgroundColor <- Color.White
        dgvContacts.BorderStyle <- BorderStyle.None
        dgvContacts.ReadOnly <- true
        dgvContacts.AllowUserToAddRows <- false
        dgvContacts.AllowUserToDeleteRows <- false
        dgvContacts.AllowUserToResizeRows <- false
        dgvContacts.SelectionMode <- DataGridViewSelectionMode.FullRowSelect
        dgvContacts.MultiSelect <- false
        dgvContacts.RowHeadersVisible <- false
        dgvContacts.AutoSizeColumnsMode <- DataGridViewAutoSizeColumnsMode.Fill
        dgvContacts.Font <- new Font("Segoe UI", 9.5f)
        dgvContacts.ColumnHeadersDefaultCellStyle.Font <- new Font("Segoe UI", 9.5f, FontStyle.Bold)
        dgvContacts.AlternatingRowsDefaultCellStyle.BackColor <- Color.FromArgb(248, 250, 252)

        let colId = new DataGridViewTextBoxColumn(Name = "Id", HeaderText = "ID", FillWeight = 12.0f)
        let colName = new DataGridViewTextBoxColumn(Name = "Name", HeaderText = "Name", FillWeight = 28.0f)
        let colPhone = new DataGridViewTextBoxColumn(Name = "Phone", HeaderText = "Phone", FillWeight = 26.0f)
        let colEmail = new DataGridViewTextBoxColumn(Name = "Email", HeaderText = "Email", FillWeight = 34.0f)
        dgvContacts.Columns.AddRange(
            [|
                colId :> DataGridViewColumn
                colName :> DataGridViewColumn
                colPhone :> DataGridViewColumn
                colEmail :> DataGridViewColumn
            |]
        )

        grpContacts.Controls.Add(dgvContacts)

        // Status / Error Banner
        pnlStatus.Bounds <- Rectangle(20, 546, 884, 52)
        pnlStatus.Anchor <- AnchorStyles.Bottom ||| AnchorStyles.Left ||| AnchorStyles.Right
        pnlStatus.BorderStyle <- BorderStyle.FixedSingle
        pnlStatus.Padding <- Padding(10, 6, 10, 6)

        lblStatus.Dock <- DockStyle.Fill
        lblStatus.Font <- new Font("Segoe UI", 9.5f)
        lblStatus.TextAlign <- ContentAlignment.MiddleLeft
        pnlStatus.Controls.Add(lblStatus)

        this.Controls.AddRange(
            [|
                lblTitle :> Control
                lblCount :> Control
                grpSearch :> Control
                grpDetails :> Control
                grpContacts :> Control
                pnlStatus :> Control
            |]
        )

    let wireEvents () =
        btnAdd.Click.Add(fun _ -> handleAdd ())
        btnUpdate.Click.Add(fun _ -> handleUpdate ())
        btnDelete.Click.Add(fun _ -> handleDelete ())
        btnClear.Click.Add(fun _ -> clearFieldsInternal true)
        btnSearch.Click.Add(fun _ -> handleSearch ())
        btnRefresh.Click.Add(fun _ -> handleRefresh ())
        dgvContacts.SelectionChanged.Add(fun _ -> populateFromSelectedRow ())
        dgvContacts.CellClick.Add(fun _ -> populateFromSelectedRow ())
        txtSearch.KeyDown.Add(fun e ->
            if e.KeyCode = Keys.Enter then
                e.SuppressKeyPress <- true
                handleSearch ())

    do
        configureLayout ()
        wireEvents ()
        bindGrid ()
        updateModeLabel ()
        setStatus false (sprintf "Loaded %d contact(s)." (Map.count state.Contacts))

    /// Parameterless constructor for normal interactive desktop execution.
    new() = new MainForm(true)

    // Public members for clean inspection and automated UI testing
    member _.CurrentState = state
    member _.SelectedContactId = selectedContactId
    member _.LastStatusMessage = lastStatusMessage
    member _.LastIsError = lastIsError
    member _.GridRowCount = dgvContacts.Rows.Count

    member _.NameInput
        with get () = txtName.Text
        and set value = txtName.Text <- value

    member _.PhoneInput
        with get () = txtPhone.Text
        and set value = txtPhone.Text <- value

    member _.EmailInput
        with get () = txtEmail.Text
        and set value = txtEmail.Text <- value

    member _.SearchInput
        with get () = txtSearch.Text
        and set value = txtSearch.Text <- value

    member _.SearchByPhoneSelected
        with get () = cmbSearchMode.SelectedIndex = 1
        and set value = cmbSearchMode.SelectedIndex <- if value then 1 else 0

    member _.TriggerAdd() = handleAdd ()
    member _.TriggerUpdate() = handleUpdate ()
    member _.TriggerDelete() = handleDelete ()
    member _.TriggerClear() = clearFieldsInternal true
    member _.TriggerSearch() = handleSearch ()
    member _.TriggerRefresh() = handleRefresh ()

    member _.SelectContactById(contactId: int) : bool =
        let matchingRow =
            dgvContacts.Rows
            |> Seq.cast<DataGridViewRow>
            |> Seq.tryFind (fun row ->
                not row.IsNewRow
                && not (isNull row.Cells.[0].Value)
                && Convert.ToInt32(row.Cells.[0].Value) = contactId)

        match matchingRow with
        | None -> false
        | Some row ->
            dgvContacts.ClearSelection()
            row.Selected <- true
            populateFromSelectedRow ()
            true
