var $actorSelect = $('#ActorSelect');
var $pdvSelect = $('#PdvSelect');

var $brandSelect = $('#TerminalBrandSelect'); // Assure-toi d'ajouter un id ici
var $modelSelect = $('#TerminalModelSelect');

// Fonctions pour PDV
function setLoadingPDV() {
    $pdvSelect.empty();
    $pdvSelect.append(new Option("Chargement...", ""));
}
function setEmptyPDV() {
    $pdvSelect.empty();
    $pdvSelect.append(new Option("Sélectionner un PDV", ""));
}

// Fonctions pour Model
function setLoadingModel() {
    $modelSelect.empty();
    $modelSelect.append(new Option("Chargement...", ""));
}
function setEmptyModel() {
    $modelSelect.empty();
    $modelSelect.append(new Option("Sélectionner un Model", ""));
}

// --- Gestion Actor / PDV ---
$actorSelect.on('change', function () {
    var actorId = $(this).val();
    if (!actorId) {
        setEmptyPDV();
        return;
    }
    setLoadingPDV();
    abp.ajax({
        url: '/Terminals/CreateModal?handler=PdvsByActor&actorId=' + actorId,
        type: 'GET'
    }).done(function (data) {
        setEmptyPDV();
        data.forEach(function (item) {
            $pdvSelect.append(new Option(item.name, item.id));
        });
    }).fail(function (err) {
        console.error("Erreur PDV :", err);
        setEmptyPDV();
    });
});

// --- Gestion Brand / Model ---
$brandSelect.on('change', function () {
    var brandId = $(this).val();
    if (!brandId) {
        setEmptyModel();
        return;
    }
    setLoadingModel();
    abp.ajax({
        url: '/Terminals/CreateModal?handler=ModelsByBrand&brandId=' + brandId,
        type: 'GET'
    }).done(function (data) {
        setEmptyModel();
        data.forEach(function (item) {
            $modelSelect.append(new Option(item.name, item.id));
        });
    }).fail(function (err) {
        console.error("Erreur Model :", err);
        setEmptyModel();
    });
});