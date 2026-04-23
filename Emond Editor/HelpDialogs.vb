Public Class HelpDialogs

    Private Sub HelpDialogs_Load(sender As Object, e As EventArgs) Handles MyBase.Load
        Dim helpTextBox As TextBox
        Me.Text = "Emond Editor - Help"
        Me.Size = New Drawing.Size(600, 600)
        Me.StartPosition = FormStartPosition.CenterParent
        helpTextBox = New TextBox()
        helpTextBox.Multiline = True
        helpTextBox.ReadOnly = True
        helpTextBox.ScrollBars = ScrollBars.Vertical
        helpTextBox.Dock = DockStyle.Fill
        helpTextBox.Font = New Drawing.Font("Arial", 11, Drawing.FontStyle.Regular)
        ' Load help text from file at runtime (only from output directory)
        Dim helpFile As String = System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "HelpDialog.txt")
        If System.IO.File.Exists(helpFile) Then
            helpTextBox.Text = System.IO.File.ReadAllText(helpFile)
        Else
            helpTextBox.Text = "Help file not found."
        End If
        Me.Controls.Add(helpTextBox)
    End Sub
End Class