# Script de debug pour l'import des terminaux
Write-Host "=== Script de Debug Import Terminaux ===" -ForegroundColor Green

Write-Host "`n1. Vérification des logs JavaScript:" -ForegroundColor Yellow
Write-Host "   - Ouvrez la console du navigateur (F12)" -ForegroundColor White
Write-Host "   - Allez sur la page des terminaux" -ForegroundColor White
Write-Host "   - Cliquez sur 'Import'" -ForegroundColor White
Write-Host "   - Regardez les logs qui commencent par [terminalImport]" -ForegroundColor White

Write-Host "`n2. Vérification des logs serveur:" -ForegroundColor Yellow
Write-Host "   - Les logs serveur apparaîtront dans la console de l'application" -ForegroundColor White
Write-Host "   - Cherchez les logs qui commencent par [ImportModal] et [TerminalImportService]" -ForegroundColor White

Write-Host "`n3. Test étape par étape:" -ForegroundColor Yellow
Write-Host "   a) Ouvrez http://192.168.88.132:44324/Terminals" -ForegroundColor White
Write-Host "   b) Cliquez sur le bouton 'Import'" -ForegroundColor White
Write-Host "   c) Sélectionnez un fichier Excel (.xlsx)" -ForegroundColor White
Write-Host "   d) Cliquez sur 'Importer'" -ForegroundColor White
Write-Host "   e) Regardez les logs dans la console du navigateur" -ForegroundColor White

Write-Host "`n4. Logs attendus:" -ForegroundColor Yellow
Write-Host "   JavaScript:" -ForegroundColor Cyan
Write-Host "   - [terminalImport] ModalManager initialized" -ForegroundColor White
Write-Host "   - [terminalImport] initModal" -ForegroundColor White
Write-Host "   - [terminalImport] Import button found: 1" -ForegroundColor White
Write-Host "   - [terminalImport] Import button clicked - event triggered" -ForegroundColor White
Write-Host "   - [terminalImport] Form submit event triggered" -ForegroundColor White
Write-Host "   - [terminalImport] AJAX request starting..." -ForegroundColor White

Write-Host "`n   Serveur:" -ForegroundColor Cyan
Write-Host "   - [ImportModal] OnPostAsync called" -ForegroundColor White
Write-Host "   - [ImportModal] ExcelFile is null: False" -ForegroundColor White
Write-Host "   - [ImportModal] ExcelFile length: [taille du fichier]" -ForegroundColor White
Write-Host "   - [TerminalImportService] ImportTerminalsFromExcelAsync called" -ForegroundColor White

Write-Host "`n5. Si le bouton ne fonctionne pas:" -ForegroundColor Red
Write-Host "   - Vérifiez que le bouton est trouvé (log: Import button found: 1)" -ForegroundColor White
Write-Host "   - Vérifiez que l'événement click est attaché" -ForegroundColor White
Write-Host "   - Vérifiez que le formulaire est trouvé" -ForegroundColor White
Write-Host "   - Vérifiez que l'URL AJAX est correcte" -ForegroundColor White

Write-Host "`n=== Fin du script de debug ===" -ForegroundColor Green
