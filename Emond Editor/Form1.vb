Imports System.Drawing.Printing
Imports System.IO
Imports System.Net.Mail
Imports System.Security.Cryptography
Imports System.Windows.Forms.VisualStyles.VisualStyleElement
Imports System.Windows.Forms.VisualStyles.VisualStyleElement.Button

Public Class Form1
    Private activeRTB As RichTextBox
    Public Class UndoRedoClass(Of T)
        Private UndoStack As Stack(Of T)
        Private RedoStack As Stack(Of T)

        Public CurrentItem As T
        Public Event UndoHappened As EventHandler(Of UndoRedoEventArgs)
        Public Event RedoHappened As EventHandler(Of UndoRedoEventArgs)

        Public Sub New()
            UndoStack = New Stack(Of T)
            RedoStack = New Stack(Of T)
        End Sub

        Public Sub Clear()
            UndoStack.Clear()
            RedoStack.Clear()
            CurrentItem = Nothing
        End Sub

        Public Sub AddItem(ByVal item As T)
            If CurrentItem IsNot Nothing Then UndoStack.Push(CurrentItem)
            CurrentItem = item
            RedoStack.Clear()
        End Sub

        Public Sub Undo()
            RedoStack.Push(CurrentItem)
            CurrentItem = UndoStack.Pop()
            RaiseEvent UndoHappened(Me, New UndoRedoEventArgs(CurrentItem))
        End Sub

        Public Sub Redo()
            UndoStack.Push(CurrentItem)
            CurrentItem = RedoStack.Pop
            RaiseEvent RedoHappened(Me, New UndoRedoEventArgs(CurrentItem))
        End Sub

        Public Function CanUndo() As Boolean
            Return UndoStack.Count > 0
        End Function

        Public Function CanRedo() As Boolean
            Return RedoStack.Count > 0
        End Function

        Public Function UndoItems() As List(Of T)
            Return UndoStack.ToList
        End Function

        Public Function RedoItems() As List(Of T)
            Return RedoStack.ToList
        End Function
    End Class

    Public Class UndoRedoEventArgs
        Inherits EventArgs

        Private _CurrentItem As Object
        Public ReadOnly Property CurrentItem() As Object
            Get
                Return _CurrentItem
            End Get
        End Property

        Public Sub New(ByVal currentItem As Object)
            _CurrentItem = currentItem
        End Sub
    End Class

    Private NewFile As String
    ' Dictionary caching and context menu------>
    Private fileMap As New Dictionary(Of RichTextBox, FileInfo)
    ' Add these fields at the top of the class
    ' ---- RichTextBox1 ----
    Private spellDictionary1 As New HashSet(Of String) From {
    "the", "and", "is", "in", "it", "you", "that", "he", "was", "for"
}

    Private misspelledWords1 As New List(Of (Start As Integer, Length As Integer, Word As String))
    Private spellContextMenu1 As New ContextMenuStrip()

    ' ---- RichTextBox2 ----
    Private spellDictionary2 As New HashSet(Of String) From {
    "the", "and", "is", "in", "it", "you", "that", "he", "was", "for"
}

    Private misspelledWords2 As New List(Of (Start As Integer, Length As Integer, Word As String))
    Private spellContextMenu2 As New ContextMenuStrip()

    Private currentMisspelledWord As String = Nothing
    ' Path to Dictionary.txt
    Private wordsFilePath As String = IO.Path.Combine(Application.StartupPath, "Dictionary.txt")
    Private Class FileInfo
        Public Property FileName As String
        Public Property FilePath As String
        Public Property FileType As String
        Public Property IsDirty As Boolean
    End Class
    ' Highlight misspelled words in RichTextBox1
    Private Sub RichTextBox1_TextChanged(sender As Object, e As EventArgs) Handles RichTextBox1.TextChanged

        misspelledWords1.Clear()

        Dim text = RichTextBox1.Text
        Dim words = System.Text.RegularExpressions.Regex.Matches(text, "\b\w+\b")

        For Each match As System.Text.RegularExpressions.Match In words

            Dim word = match.Value.ToLower()

            If Not spellDictionary1.Contains(word) Then
                misspelledWords1.Add((match.Index, match.Length, match.Value))
            End If

        Next

    End Sub
    Private Sub RichTextBox1_MouseUp(sender As Object, e As MouseEventArgs) Handles RichTextBox1.MouseUp

        If e.Button <> MouseButtons.Right Then Return

        ' =========================
        ' CLEAR MENU
        ' =========================
        spellContextMenu1.Items.Clear()

        ' =========================
        ' CUT / COPY / PASTE
        ' =========================
        spellContextMenu1.Items.Add("Cut", Nothing, Sub() RichTextBox1.Cut())
        spellContextMenu1.Items.Add("Copy", Nothing, Sub() RichTextBox1.Copy())
        spellContextMenu1.Items.Add("Paste", Nothing, Sub() RichTextBox1.Paste())

        spellContextMenu1.Items.Add(New ToolStripSeparator())

        ' =========================
        ' SPELL CHECK SECTION
        ' =========================

        Dim pos = RichTextBox1.GetCharIndexFromPosition(e.Location)

        For Each miss In misspelledWords1

            If pos >= miss.Start AndAlso pos < miss.Start + miss.Length Then

                Dim suggestions = GetSuggestions1(miss.Word)

                spellContextMenu1.Items.Add(New ToolStripSeparator())

                If suggestions IsNot Nothing AndAlso suggestions.Count > 0 Then

                    For Each s In suggestions

                        Dim item As New ToolStripMenuItem(CStr(s))

                        AddHandler item.Click, AddressOf Suggestion1_Click

                        spellContextMenu1.Items.Add(item)

                    Next

                Else
                    spellContextMenu1.Items.Add("No suggestions").Enabled = False
                End If

                spellContextMenu1.Items.Add(New ToolStripSeparator())

                spellContextMenu1.Items.Add("Add to dictionary", Nothing,
                Sub()
                    SaveWordToDictionary(miss.Word)
                    RichTextBox1_TextChanged(Nothing, Nothing)
                End Sub)

                Exit For

            End If

        Next

        ' =========================
        ' SHOW MENU
        ' =========================
        spellContextMenu1.Show(RichTextBox1, e.Location)

    End Sub
    ' Show context menu with suggestions on right-click
    Private Sub RichTextBox2_MouseUp(sender As Object, e As MouseEventArgs) Handles RichTextBox2.MouseUp

        If e.Button <> MouseButtons.Right Then Return

        ' =========================
        ' CLEAR MENU
        ' =========================
        spellContextMenu2.Items.Clear()

        ' =========================
        ' CUT / COPY / PASTE
        ' =========================
        spellContextMenu2.Items.Add("Cut", Nothing, Sub() RichTextBox2.Cut())
        spellContextMenu2.Items.Add("Copy", Nothing, Sub() RichTextBox2.Copy())
        spellContextMenu2.Items.Add("Paste", Nothing, Sub() RichTextBox2.Paste())

        spellContextMenu2.Items.Add(New ToolStripSeparator())

        ' =========================
        ' SPELL CHECK SECTION
        ' =========================

        Dim pos = RichTextBox2.GetCharIndexFromPosition(e.Location)

        For Each miss In misspelledWords2

            If pos >= miss.Start AndAlso pos < miss.Start + miss.Length Then

                ' 🔥 FIX #1: use correct function
                Dim suggestions = GetSuggestions2(miss.Word)

                spellContextMenu2.Items.Add(New ToolStripSeparator())

                If suggestions IsNot Nothing AndAlso suggestions.Count > 0 Then

                    For Each s In suggestions

                        Dim item As New ToolStripMenuItem(CStr(s))

                        ' 🔥 click handler
                        AddHandler item.Click, AddressOf Suggestion2_Click

                        spellContextMenu2.Items.Add(item)

                    Next

                Else
                    spellContextMenu2.Items.Add("No suggestions").Enabled = False
                End If

                spellContextMenu2.Items.Add(New ToolStripSeparator())

                spellContextMenu2.Items.Add("Add to dictionary", Nothing,
                Sub()
                    SaveWordToDictionary(miss.Word)
                    RichTextBox2_TextChanged(Nothing, Nothing)
                End Sub)

                Exit For

            End If

        Next

        ' =========================
        ' SHOW MENU
        ' =========================
        spellContextMenu2.Show(RichTextBox2, e.Location)

    End Sub
    Private Sub Suggestion2_Click(sender As Object, e As EventArgs)

        Dim menuItem = CType(sender, ToolStripMenuItem)
        Dim replacement = menuItem.Text

        Dim selStart = RichTextBox2.SelectionStart
        Dim wordStart As Integer = -1
        Dim wordLen As Integer = 0

        For Each miss In misspelledWords2

            If selStart >= miss.Start AndAlso selStart <= miss.Start + miss.Length Then
                wordStart = miss.Start
                wordLen = miss.Length
                Exit For
            End If

        Next

        If wordStart = -1 AndAlso currentMisspelledWord IsNot Nothing Then
            wordStart = RichTextBox2.Text.IndexOf(currentMisspelledWord)
            wordLen = currentMisspelledWord.Length
        End If

        If wordStart >= 0 Then
            RichTextBox2.Select(wordStart, wordLen)
            RichTextBox2.SelectedText = replacement
        End If

        RichTextBox2_TextChanged(Nothing, Nothing)

    End Sub
    ' Replace the misspelled word with the selected suggestion (fixes cursor/replace bug)
    Private Sub Suggestion1_Click(sender As Object, e As EventArgs)

        Dim menuItem = CType(sender, ToolStripMenuItem)
        Dim replacement = menuItem.Text

        Dim selStart = RichTextBox1.SelectionStart
        Dim wordStart As Integer = -1
        Dim wordLen As Integer = 0

        For Each miss In misspelledWords1

            If selStart >= miss.Start AndAlso selStart <= miss.Start + miss.Length Then
                wordStart = miss.Start
                wordLen = miss.Length
                Exit For
            End If

        Next

        If wordStart = -1 AndAlso currentMisspelledWord IsNot Nothing Then
            wordStart = RichTextBox1.Text.IndexOf(currentMisspelledWord)
            wordLen = currentMisspelledWord.Length
        End If

        If wordStart >= 0 Then
            RichTextBox1.Select(wordStart, wordLen)
            RichTextBox1.SelectedText = replacement
        End If

        RichTextBox1_TextChanged(Nothing, Nothing)

    End Sub

    ' Simple suggestion logic: words in dictionary with Levenshtein distance <= 2
    Private Function GetSuggestions1(word As String) As List(Of String)

        Dim suggestions As New List(Of String)()

        For Each dictWord In spellDictionary1

            If LevenshteinDistance(word.ToLower(), dictWord) <= 2 Then
                suggestions.Add(dictWord)
            End If

        Next

        Return suggestions

    End Function
    Private Function GetSuggestions2(word As String) As List(Of String)

        Dim suggestions As New List(Of String)()

        For Each dictWord In spellDictionary2

            If LevenshteinDistance(word.ToLower(), dictWord) <= 2 Then
                suggestions.Add(dictWord)
            End If

        Next

        Return suggestions

    End Function
    ' Levenshtein distance implementation
    Private Function LevenshteinDistance(s As String, t As String) As Integer
        Dim n = s.Length
        Dim m = t.Length
        Dim d(n, m) As Integer
        If n = 0 Then Return m
        If m = 0 Then Return n
        For i = 0 To n
            d(i, 0) = i
        Next
        For j = 0 To m
            d(0, j) = j
        Next
        For i = 1 To n
            For j = 1 To m
                Dim cost = If(s(i - 1) = t(j - 1), 0, 1)
                d(i, j) = Math.Min(Math.Min(d(i - 1, j) + 1, d(i, j - 1) + 1), d(i - 1, j - 1) + cost)
            Next
        Next
        Return d(n, m)
    End Function

    ' Optional: Add event handler for RichTextBox1 in constructor or Load
    Private Sub Form1_Load(sender As Object, e As EventArgs) Handles MyBase.Load
        LoadDictionary()
        loadenewfile()
    End Sub
    Private Sub loadenewfile()
        ToolStripStatusLabel1.Text = "Untitled"
        ToolStripStatusLabel2.Text = "Untitled"
    End Sub

    ' Load dictionary from Words.txt into cache ONCE at startup
    Private Sub LoadDictionary()

        spellDictionary1.Clear()
        spellDictionary2.Clear()

        If IO.File.Exists(wordsFilePath) Then

            For Each line In IO.File.ReadAllLines(wordsFilePath)

                Dim word = line.Trim().ToLower()

                If word <> "" Then
                    spellDictionary1.Add(word)
                    spellDictionary2.Add(word)
                End If

            Next

        Else
            MessageBox.Show("Dictionary.txt not found!")
        End If

    End Sub

    ' Add a word to the cache and persist to file in alphabetical order
    Private Sub SaveWordToDictionary(word As String)

        word = word.Trim().ToLower()
        If word = "" Then Return

        If Not spellDictionary1.Contains(word) Then
            spellDictionary1.Add(word)
            spellDictionary2.Add(word)
        End If

        Dim allWords = spellDictionary1.ToList()
        allWords.Sort()

        IO.File.WriteAllLines(wordsFilePath, allWords)

    End Sub

    ' Add word to dictionary and persist to file
    Private Sub AddToDictionary_Click(sender As Object, e As EventArgs)
        If currentMisspelledWord IsNot Nothing Then
            SaveWordToDictionary(currentMisspelledWord)
            RichTextBox1_TextChanged(Nothing, Nothing)
        End If
    End Sub

    Private Sub ToolStripButton1_Click(sender As Object, e As EventArgs) Handles ToolStripButton1.Click


        Dim searchText As String = ToolStripTextBox1.Text
        If String.IsNullOrWhiteSpace(searchText) Then Exit Sub


        Dim index As Integer = 0
        Dim foundAny As Boolean = False

        While index < RichTextBox1.Text.Length

            Dim foundIndex As Integer =
            RichTextBox1.Text.IndexOf(searchText, index, StringComparison.OrdinalIgnoreCase)

            If foundIndex = -1 Then Exit While

            RichTextBox1.Select(foundIndex, searchText.Length)
            RichTextBox1.SelectionBackColor = Color.LightGreen

            foundAny = True
            index = foundIndex + searchText.Length

        End While

        RichTextBox1.SelectionStart = 0
        RichTextBox1.SelectionLength = 0



        If Not foundAny Then
            MessageBox.Show("Word not found")
        End If
    End Sub

    Private Sub ToolStripButton1_Click_1(sender As Object, e As EventArgs) Handles ToolStripButton1.Click
        Dim searchText As String = ToolStripTextBox1.Text
        If String.IsNullOrWhiteSpace(searchText) Then Exit Sub


        Dim index As Integer = 0
        Dim foundAny As Boolean = False

        While index < RichTextBox1.Text.Length

            Dim foundIndex As Integer =
            RichTextBox1.Text.IndexOf(searchText, index, StringComparison.OrdinalIgnoreCase)

            If foundIndex = -1 Then Exit While

            RichTextBox1.Select(foundIndex, searchText.Length)
            RichTextBox1.SelectionBackColor = Color.LightGreen

            foundAny = True
            index = foundIndex + searchText.Length

        End While

        RichTextBox1.SelectionStart = 0
        RichTextBox1.SelectionLength = 0
        ToolStripTextBox1.Clear()

        If Not foundAny Then
            MessageBox.Show("Word not found")
        End If
    End Sub

    Private Sub ToolStripButton2_Click(sender As Object, e As EventArgs) Handles ToolStripButton2.Click


        Dim findWord As String = InputBox("Enter the word to find:", "Find")
        If String.IsNullOrWhiteSpace(findWord) Then Exit Sub

        Dim replaceWord As String = InputBox("Enter the word to replace it with:", "Replace")



        ' Replace text safely
        RichTextBox1.Text = System.Text.RegularExpressions.Regex.Replace(
        RichTextBox1.Text,
        "\b" & System.Text.RegularExpressions.Regex.Escape(findWord) & "\b",
        replaceWord,
        System.Text.RegularExpressions.RegexOptions.IgnoreCase
    )



        ' 🔥 IMPORTANT: FULL CLEAN REBUILD (not partial spellcheck)



        ' Mark file as modified (*)


        MessageBox.Show("Replace complete!", "Done")
    End Sub

    Private Sub ToolStripButton3_Click(sender As Object, e As EventArgs) Handles ToolStripButton3.Click
        RemoveHighlights()
    End Sub
    Private Sub RemoveHighlights()

        Dim rtbList As RichTextBox() = {RichTextBox1, RichTextBox2}

        For Each rtb In rtbList

            If rtb Is Nothing Then Continue For

            Dim caret = rtb.SelectionStart

            rtb.SelectAll()
            rtb.SelectionBackColor = Color.Transparent

            rtb.SelectionStart = caret
            rtb.SelectionLength = 0

        Next

    End Sub

    Private Sub RichTextFileToolStripMenuItem_Click(sender As Object, e As EventArgs) Handles RichTextFileToolStripMenuItem.Click
        Dim ofd As New OpenFileDialog()
        ofd.Filter = "Rich Text Files (*.rtf)|*.rtf"
        Dim result = ofd.ShowDialog()
        If ofd.FileName IsNot Nothing AndAlso result = DialogResult.OK Then
            Try
                RichTextBox1.LoadFile(ofd.FileName)
            Catch ex As Exception
                MessageBox.Show("Error loading file: " & ex.Message)
            End Try
        End If
    End Sub

    Private Sub TextFileToolStripMenuItem_Click(sender As Object, e As EventArgs) Handles TextFileToolStripMenuItem.Click
        Dim ofd As New OpenFileDialog()
        ofd.Filter = "Text Files (*.txt)|*.txt"
        Dim result = ofd.ShowDialog()
        If ofd.FileName IsNot Nothing AndAlso result = DialogResult.OK Then
            Try
                RichTextBox1.LoadFile(ofd.FileName, RichTextBoxStreamType.PlainText)
            Catch ex As Exception
                MessageBox.Show("Error loading file: " & ex.Message)
            End Try
        End If
    End Sub





    Private Sub RichTextFilesToolStripMenuItem_Click(sender As Object, e As EventArgs) Handles RichTextFilesToolStripMenuItem.Click
        Dim ofd As New OpenFileDialog()
        ofd.Filter = "Rich Text Files (*.rtf)|*.rtf"
        Dim result = ofd.ShowDialog()
        If ofd.FileName IsNot Nothing AndAlso result = DialogResult.OK Then
            Try
                RichTextBox2.LoadFile(ofd.FileName)
            Catch ex As Exception
                MessageBox.Show("Error loading file: " & ex.Message)
            End Try
        End If
    End Sub

    Private Sub TextFilesToolStripMenuItem_Click(sender As Object, e As EventArgs) Handles TextFilesToolStripMenuItem.Click
        Dim ofd As New OpenFileDialog()
        ofd.Filter = "Text Files (*.txt)|*.txt"
        Dim result = ofd.ShowDialog()
        If ofd.FileName IsNot Nothing AndAlso result = DialogResult.OK Then
            Try
                RichTextBox2.LoadFile(ofd.FileName, RichTextBoxStreamType.PlainText)
            Catch ex As Exception
                MessageBox.Show("Error loading file: " & ex.Message)
            End Try
        End If
    End Sub





    Private Sub ToolStripButton4_Click(sender As Object, e As EventArgs) Handles ToolStripButton4.Click
        Dim searchText As String = ToolStripTextBox2.Text
        If String.IsNullOrWhiteSpace(searchText) Then Exit Sub


        Dim index As Integer = 0
        Dim foundAny As Boolean = False

        While index < RichTextBox2.Text.Length

            Dim foundIndex As Integer =
            RichTextBox2.Text.IndexOf(searchText, index, StringComparison.OrdinalIgnoreCase)

            If foundIndex = -1 Then Exit While

            RichTextBox2.Select(foundIndex, searchText.Length)
            RichTextBox2.SelectionBackColor = Color.LightGreen

            foundAny = True
            index = foundIndex + searchText.Length

        End While

        RichTextBox2.SelectionStart = 0
        RichTextBox2.SelectionLength = 0
        ToolStripTextBox2.Clear()

        If Not foundAny Then
            MessageBox.Show("Word not found")
        End If
    End Sub

    Private Sub ToolStripButton5_Click(sender As Object, e As EventArgs) Handles ToolStripButton5.Click
        Dim findWord As String = InputBox("Enter the word to find:", "Find")
        If String.IsNullOrWhiteSpace(findWord) Then Exit Sub

        Dim replaceWord As String = InputBox("Enter the word to replace it with:", "Replace")



        ' Replace text safely
        RichTextBox2.Text = System.Text.RegularExpressions.Regex.Replace(
        RichTextBox2.Text,
        "\b" & System.Text.RegularExpressions.Regex.Escape(findWord) & "\b",
        replaceWord,
        System.Text.RegularExpressions.RegexOptions.IgnoreCase
    )



        ' 🔥 IMPORTANT: FULL CLEAN REBUILD (not partial spellcheck)



        ' Mark file as modified (*)


        MessageBox.Show("Replace complete!", "Done")
    End Sub

    Private Sub ToolStripButton6_Click(sender As Object, e As EventArgs) Handles ToolStripButton6.Click
        RemoveHighlights()
    End Sub

    '---------------richtextbox spellcheck-------------------------


    Private Sub RichTextBox2_TextChanged(sender As Object, e As EventArgs) Handles RichTextBox2.TextChanged

        misspelledWords2.Clear()

        Dim text = RichTextBox2.Text
        Dim words = System.Text.RegularExpressions.Regex.Matches(text, "\b\w+\b")

        For Each match As System.Text.RegularExpressions.Match In words

            Dim word = match.Value.ToLower()

            If Not spellDictionary2.Contains(word) Then
                misspelledWords2.Add((match.Index, match.Length, match.Value))
            End If

        Next

    End Sub

    Private Sub NewFileToolStripMenuItem_Click(sender As Object, e As EventArgs) Handles NewFileToolStripMenuItem.Click
        Dim fileName As String = InputBox("Enter new file name:", "New File")
        If String.IsNullOrWhiteSpace(fileName) Then Exit Sub

        For Each c In IO.Path.GetInvalidFileNameChars()
            fileName = fileName.Replace(c, "")
        Next

        If fileName.Trim() = "" Then Exit Sub

        fileMap(RichTextBox1) = New FileInfo With {
        .FileName = fileName,
        .FilePath = "",   ' IMPORTANT: no path yet = forces Save As
        .FileType = "NEW",
        .IsDirty = True
    }

        RichTextBox1.Clear()
        ToolStripStatusLabel1.Text = fileName
    End Sub

    Private Sub SaveAsToolStripMenuItem_Click(sender As Object, e As EventArgs) Handles SaveAsToolStripMenuItem.Click
        If fileMap.ContainsKey(RichTextBox1) Then

            Dim info = fileMap(RichTextBox1)

            If String.IsNullOrWhiteSpace(info.FilePath) Then
                SaveAsFile1()
                Exit Sub
            End If

            If info.FilePath.ToLower().EndsWith(".rtf") Then
                RichTextBox1.SaveFile(info.FilePath, RichTextBoxStreamType.RichText)
            Else
                IO.File.WriteAllText(info.FilePath, RichTextBox1.Text)
            End If

            info.IsDirty = False
            fileMap(RichTextBox1) = info

            ToolStripStatusLabel1.Text = "Saved: " & info.FileName

        Else
            SaveAsFile1()
        End If

    End Sub
    Private Sub SaveAsFile1()

        Dim dlg As New SaveFileDialog()

        dlg.Filter = "Text File (*.txt)|*.txt|Rich Text File (*.rtf)|*.rtf"
        dlg.Title = "Save As"

        If dlg.ShowDialog() <> DialogResult.OK Then Exit Sub

        Dim filePath = dlg.FileName
        Dim fileName = IO.Path.GetFileName(filePath)

        If filePath.ToLower().EndsWith(".rtf") Then
            RichTextBox1.SaveFile(filePath, RichTextBoxStreamType.RichText)
        Else
            IO.File.WriteAllText(filePath, RichTextBox1.Text)
        End If

        fileMap(RichTextBox1) = New FileInfo With {
        .FileName = fileName,
        .FilePath = filePath,
        .FileType = IO.Path.GetExtension(filePath),
        .IsDirty = False
    }

        ToolStripStatusLabel1.Text = "Saved: " & fileName

    End Sub

    Private Sub SaveAsToolStripMenuItem1_Click(sender As Object, e As EventArgs) Handles SaveAsToolStripMenuItem1.Click
        SaveAsFile1()
    End Sub

    Private Sub NewToolStripMenuItem_Click(sender As Object, e As EventArgs) Handles NewToolStripMenuItem.Click

        Dim fileName As String = InputBox("Enter new file name:", "New File")
        If String.IsNullOrWhiteSpace(fileName) Then Exit Sub

        For Each c In IO.Path.GetInvalidFileNameChars()
            fileName = fileName.Replace(c, "")
        Next

        If fileName.Trim() = "" Then Exit Sub

        fileMap(RichTextBox2) = New FileInfo With {
        .FileName = fileName,
        .FilePath = "",
        .FileType = "NEW",
        .IsDirty = True
    }

        RichTextBox2.Clear()
        ToolStripStatusLabel2.Text = fileName
    End Sub

    Private Sub SaveToolStripMenuItem1_Click(sender As Object, e As EventArgs) Handles SaveToolStripMenuItem1.Click
        If fileMap.ContainsKey(RichTextBox2) Then

            Dim info = fileMap(RichTextBox2)

            If String.IsNullOrWhiteSpace(info.FilePath) Then
                SaveAsFile12()
                Exit Sub
            End If

            If info.FilePath.ToLower().EndsWith(".rtf") Then
                RichTextBox2.SaveFile(info.FilePath, RichTextBoxStreamType.RichText)
            Else
                IO.File.WriteAllText(info.FilePath, RichTextBox2.Text)
            End If

            info.IsDirty = False
            fileMap(RichTextBox2) = info

            ToolStripStatusLabel2.Text = "Saved: " & info.FileName

        Else
            SaveAsFile12()
        End If
    End Sub
    Private Sub SaveAsFile12()

        Dim dlg As New SaveFileDialog()

        dlg.Filter = "Text File (*.txt)|*.txt|Rich Text File (*.rtf)|*.rtf"
        dlg.Title = "Save As"

        If dlg.ShowDialog() <> DialogResult.OK Then Exit Sub

        Dim filePath = dlg.FileName
        Dim fileName = IO.Path.GetFileName(filePath)

        If filePath.ToLower().EndsWith(".rtf") Then
            RichTextBox2.SaveFile(filePath, RichTextBoxStreamType.RichText)
        Else
            IO.File.WriteAllText(filePath, RichTextBox2.Text)
        End If

        fileMap(RichTextBox2) = New FileInfo With {
        .FileName = fileName,
        .FilePath = filePath,
        .FileType = IO.Path.GetExtension(filePath),
        .IsDirty = False
    }

        ToolStripStatusLabel2.Text = "Saved: " & fileName

    End Sub

    Private Sub SaveAsToolStripMenuItem2_Click(sender As Object, e As EventArgs) Handles SaveAsToolStripMenuItem2.Click
        SaveAsFile12()
    End Sub

    Private Sub ToolStripButton7_Click(sender As Object, e As EventArgs) Handles ToolStripButton7.Click
        RichTextBox1.Undo()
        RichTextBox1.Select()
    End Sub

    Private Sub ToolStripButton8_Click(sender As Object, e As EventArgs) Handles ToolStripButton8.Click
        RichTextBox1.Redo()
        RichTextBox1.Select()
    End Sub

    Private Sub ToolStripButton9_Click(sender As Object, e As EventArgs) Handles ToolStripButton9.Click
        RichTextBox2.Undo()
        RichTextBox2.Select()
    End Sub

    Private Sub ToolStripButton10_Click(sender As Object, e As EventArgs) Handles ToolStripButton10.Click
        RichTextBox2.Redo()
        RichTextBox2.Select()
    End Sub

    Private Sub ToolStripButton11_Click(sender As Object, e As EventArgs) Handles ToolStripButton11.Click
        Dim fontDialog As New FontDialog()
        If fontDialog.ShowDialog() = DialogResult.OK Then
            RichTextBox1.Font = fontDialog.Font
        End If

    End Sub

    Private Sub ToolStripButton12_Click(sender As Object, e As EventArgs) Handles ToolStripButton12.Click
        Dim fontDialog As New FontDialog()
        If fontDialog.ShowDialog() = DialogResult.OK Then
            RichTextBox2.Font = fontDialog.Font
        End If

    End Sub

    Private Sub ToolStripButton13_Click(sender As Object, e As EventArgs) Handles ToolStripButton13.Click
        HelpDialogs.Show()
    End Sub
    Private Sub PrintDocument1_PrintPage(sender As Object, e As Printing.PrintPageEventArgs) Handles PrintDocument1.PrintPage

        If activeRTB Is Nothing Then Exit Sub

        Dim printFont As Font = activeRTB.Font

        e.Graphics.DrawString(activeRTB.Text, printFont, Brushes.Black, e.MarginBounds)

    End Sub
    Private Sub ToolStripButton14_Click(sender As Object, e As EventArgs) Handles ToolStripButton14.Click
        activeRTB = RichTextBox1
        PrintPreviewDialog1.Document = PrintDocument1
        PrintPreviewDialog1.ShowDialog()
    End Sub

    Private Sub ToolStripButton15_Click(sender As Object, e As EventArgs) Handles ToolStripButton15.Click
        activeRTB = RichTextBox2
        PrintPreviewDialog1.Document = PrintDocument1
        PrintPreviewDialog1.ShowDialog()
    End Sub
End Class
