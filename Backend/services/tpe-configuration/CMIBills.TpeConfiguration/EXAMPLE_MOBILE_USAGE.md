# 📱 Exemple d'Usage Mobile - Menus TPE

## 🎯 Structure Ultra-Simplifiée

### **JSON de Configuration**
```json
{
  "menu_configuration": [
    {
      "show": true,
      "label": "payer une créance"
    },
    {
      "show": true,
      "label": "Declarer une créance"
    },
    {
      "show": true,
      "label": "scanner un qr code fatourati"
    },
    {
      "show": false,
      "label": "Dérniere créance en attente"
    },
    {
      "show": true,
      "label": "Vérifier le paiement d'une créance"
    }
  ]
}
```

## 📱 Exemples d'Implémentation

### **1. JavaScript/TypeScript (React Native)**

```typescript
interface Menu {
  show: boolean;
  label: string;
}

interface MenuConfig {
  menus: Menu[] | null;
}

// Fonction pour charger et afficher les menus
async function loadAndDisplayMenus() {
  try {
    const response = await fetch('/api/tpe-configuration/menu-configuration');
    const data = await response.json();
    
    if (data.data.menu_configuration) {
      // Filtrer les menus visibles
      const visibleMenus = data.data.menu_configuration.filter((menu: Menu) => menu.show);
      
      console.log('Menus disponibles:');
      visibleMenus.forEach((menu: Menu) => {
        console.log(`✅ ${menu.label}`);
        // Ici vous pouvez créer vos boutons de menu
        createMenuButton(menu.label);
      });
    } else {
      console.log('❌ Aucun menu disponible (push désactivé)');
      showNoMenusMessage();
    }
  } catch (error) {
    console.error('Erreur lors du chargement des menus:', error);
  }
}

// Fonction pour créer un bouton de menu
function createMenuButton(label: string) {
  // Logique pour créer un bouton avec le label
  console.log(`Création du bouton: ${label}`);
}
```

### **2. Flutter (Dart)**

```dart
class Menu {
  final bool show;
  final String label;
  
  Menu({required this.show, required this.label});
  
  factory Menu.fromJson(Map<String, dynamic> json) {
    return Menu(
      show: json['show'] ?? false,
      label: json['label'] ?? '',
    );
  }
}

class TpeMenuService {
  Future<List<Menu>> loadMenus() async {
    try {
      final response = await http.get(
        Uri.parse('/api/tpe-configuration/menu-configuration')
      );
      
      if (response.statusCode == 200) {
        final data = json.decode(response.body);
        
        if (data['data']['menu_configuration'] != null) {
          final List<dynamic> menusJson = data['data']['menu_configuration'];
          final List<Menu> menus = menusJson
              .map((menuJson) => Menu.fromJson(menuJson))
              .toList();
          
          // Filtrer les menus visibles
          return menus.where((menu) => menu.show).toList();
        }
      }
      
      return []; // Aucun menu disponible
    } catch (e) {
      print('Erreur lors du chargement des menus: $e');
      return [];
    }
  }
}

// Utilisation dans un widget Flutter
class MenuScreen extends StatefulWidget {
  @override
  _MenuScreenState createState() => _MenuScreenState();
}

class _MenuScreenState extends State<MenuScreen> {
  List<Menu> menus = [];
  
  @override
  void initState() {
    super.initState();
    loadMenus();
  }
  
  Future<void> loadMenus() async {
    final menuService = TpeMenuService();
    final loadedMenus = await menuService.loadMenus();
    
    setState(() {
      menus = loadedMenus;
    });
  }
  
  @override
  Widget build(BuildContext context) {
    return Scaffold(
      appBar: AppBar(title: Text('Menus TPE')),
      body: menus.isEmpty
          ? Center(child: Text('Aucun menu disponible'))
          : ListView.builder(
              itemCount: menus.length,
              itemBuilder: (context, index) {
                final menu = menus[index];
                return ListTile(
                  title: Text(menu.label),
                  onTap: () => _handleMenuTap(menu.label),
                );
              },
            ),
    );
  }
  
  void _handleMenuTap(String label) {
    // Gérer le tap sur le menu
    print('Menu sélectionné: $label');
  }
}
```

### **3. Android (Kotlin)**

```kotlin
data class Menu(
    val show: Boolean,
    val label: String
)

class TpeMenuRepository {
    suspend fun getMenus(): List<Menu>? {
        return try {
            val response = apiService.getMenuConfiguration()
            response.data.menus?.filter { it.show }
        } catch (e: Exception) {
            Log.e("TpeMenuRepository", "Erreur lors du chargement des menus", e)
            null
        }
    }
}

class MenuViewModel : ViewModel() {
    private val repository = TpeMenuRepository()
    private val _menus = MutableLiveData<List<Menu>>()
    val menus: LiveData<List<Menu>> = _menus
    
    fun loadMenus() {
        viewModelScope.launch {
            val loadedMenus = repository.getMenus()
            _menus.value = loadedMenus ?: emptyList()
        }
    }
}

class MenuActivity : AppCompatActivity() {
    private lateinit var viewModel: MenuViewModel
    private lateinit var adapter: MenuAdapter
    
    override fun onCreate(savedInstanceState: Bundle?) {
        super.onCreate(savedInstanceState)
        setContentView(R.layout.activity_menu)
        
        viewModel = ViewModelProvider(this)[MenuViewModel::class.java]
        adapter = MenuAdapter { menu ->
            handleMenuClick(menu.label)
        }
        
        recyclerView.adapter = adapter
        
        viewModel.menus.observe(this) { menus ->
            adapter.submitList(menus)
        }
        
        viewModel.loadMenus()
    }
    
    private fun handleMenuClick(label: String) {
        // Gérer le clic sur le menu
        Log.d("MenuActivity", "Menu sélectionné: $label")
    }
}
```

### **4. iOS (Swift)**

```swift
struct Menu: Codable {
    let show: Bool
    let label: String
}

struct MenuConfiguration: Codable {
    let menuConfiguration: [Menu]?
}

class TpeMenuService {
    func loadMenus(completion: @escaping ([Menu]) -> Void) {
        guard let url = URL(string: "/api/tpe-configuration/menu-configuration") else {
            completion([])
            return
        }
        
        URLSession.shared.dataTask(with: url) { data, response, error in
            if let data = data {
                do {
                    let config = try JSONDecoder().decode(MenuConfiguration.self, from: data)
                    let visibleMenus = config.menuConfiguration?.filter { $0.show } ?? []
                    DispatchQueue.main.async {
                        completion(visibleMenus)
                    }
                } catch {
                    print("Erreur lors du décodage: \(error)")
                    DispatchQueue.main.async {
                        completion([])
                    }
                }
            } else {
                DispatchQueue.main.async {
                    completion([])
                }
            }
        }.resume()
    }
}

class MenuViewController: UIViewController {
    @IBOutlet weak var tableView: UITableView!
    
    private var menus: [Menu] = []
    private let menuService = TpeMenuService()
    
    override func viewDidLoad() {
        super.viewDidLoad()
        loadMenus()
    }
    
    private func loadMenus() {
        menuService.loadMenus { [weak self] menus in
            self?.menus = menus
            self?.tableView.reloadData()
        }
    }
}

extension MenuViewController: UITableViewDataSource {
    func tableView(_ tableView: UITableView, numberOfRowsInSection section: Int) -> Int {
        return menus.count
    }
    
    func tableView(_ tableView: UITableView, cellForRowAt indexPath: IndexPath) -> UITableViewCell {
        let cell = tableView.dequeueReusableCell(withIdentifier: "MenuCell", for: indexPath)
        let menu = menus[indexPath.row]
        cell.textLabel?.text = menu.label
        return cell
    }
}

extension MenuViewController: UITableViewDelegate {
    func tableView(_ tableView: UITableView, didSelectRowAt indexPath: IndexPath) {
        let menu = menus[indexPath.row]
        handleMenuSelection(menu.label)
    }
    
    private func handleMenuSelection(_ label: String) {
        print("Menu sélectionné: \(label)")
        // Gérer la sélection du menu
    }
}
```

## 🎯 Avantages de cette Structure

1. **✅ Ultra-Simple** : `{ show: true, label: "..." }`
2. **✅ Efficace** : Filtrage avec `.filter(menu => menu.show)`
3. **✅ Flexible** : Facile à ajouter de nouveaux menus
4. **✅ Performant** : Structure JSON minimale
5. **✅ Intuitif** : Les développeurs comprennent immédiatement

## 🚀 Test de l'API

```bash
# Test avec push activé
curl -X GET "http://localhost:5000/api/tpe-configuration/menu-configuration"

# Test avec push désactivé
curl -X GET "http://localhost:5000/api/tpe-configuration/test-menu-logic?pushModeActive=false"
```

Cette structure est **parfaite** pour les développeurs mobile ! 🎯
