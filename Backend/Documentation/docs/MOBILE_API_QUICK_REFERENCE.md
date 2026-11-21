# Mobile API Quick Reference

**Print this page** - Keep it handy while integrating!

---

## 🔐 SoftPOS Login

```
POST http://auth-server:44306/api/auth/softpos/login

Request:
{
  "userName": "john.doe",
  "password": "password123",
  "deviceToken": "550e8400-e29b-41d4-a716-446655440000",
  "hardwareFingerprint": "a665a45920422f9d417e4867efdc4fb8a04a1f3fff1fa07e998e86f7f7a27ae3"
}

Response (200 OK):
{
  "accessToken": "eyJhbGc...",
  "expiresIn": 900,
  "tokenType": "Bearer",
  "hasAccess": true,
  "isFirstLogin": false
}

Errors:
- 400: Missing/invalid fields
- 401: Invalid credentials
- 403: SOFTPOS_DEVICE_MISMATCH (different device)
- 429: Too many login attempts
```

---

## 🎯 SoftPOS Configuration

```
GET http://merchant-config:44301/api/merchantconfiguration/{terminalId}/softpos-config

Headers:
Authorization: Bearer {accessToken}
Content-Type: application/json

Response (200 OK):
{
  "status": "success",
  "deviceConfig": {
    "terminalId": "...",
    "terminalCode": "TERMINAL_001",
    "paymentMethods": [
      {
        "methodCode": "CARD",
        "methodName": "Credit Card",
        "modes": [
          {
            "modeCode": "CONTACTLESS",
            "modeName": "Contactless",
            "config": { "maxAmount": 50000 }
          }
        ]
      }
    ]
  },
  "accessHierarchy": {
    "operators": [...],
    "pdvs": [...],
    "terminals": [...]
  },
  "metadata": {
    "cacheStatus": "HIT",
    "cacheAge": 45
  }
}

Errors:
- 401: Invalid/missing token
- 403: No access to terminal
- 404: Terminal not found
```

---

## ⏱️ Important Timings

| Item | Value | Notes |
|------|-------|-------|
| Token TTL | 15 min | Re-login when expired |
| Cache HIT | 10-20ms | Subsequent requests |
| Cache MISS | 150-300ms | First request after server restart |
| Config Cache TTL | 60 min | Auto-invalidates on server update |

---

## 🔒 Token Storage

**NEVER store tokens in:**
- ❌ SharedPreferences / UserDefaults
- ❌ Plain text files
- ❌ Application logs

**ALWAYS store in:**
- ✅ iOS: Keychain
- ✅ Android: EncryptedSharedPreferences
- ✅ Use device encryption at rest

---

## 💡 Quick Tips

1. **First login slower?** Normal - config loaded from DB (MISS)
2. **Token expired (401)?** Re-login with same credentials
3. **403 error?** User not assigned to this terminal
4. **Offline mode?** Cache config locally, sync when online
5. **Testing?** Use Swagger UI on each service for interactive testing

---

## 🛠️ Debug Info

Check `metadata` in config response:
```json
"metadata": {
  "cacheStatus": "HIT",        // Cache or DB?
  "cacheAge": 45,               // Seconds old (HIT only)
  "lastRefresh": "2026-04-28T10:30:00Z"
}
```

---

## 📱 Example Implementation (Swift)

```swift
import Foundation

class SoftPOSAuthService {
    static let baseURL = "http://auth-server:44306"
    
    static func login(
        userName: String,
        password: String,
        deviceToken: String,
        fingerprint: String
    ) async throws -> AuthResponse {
        let endpoint = "\(baseURL)/api/auth/softpos/login"
        var request = URLRequest(url: URL(string: endpoint)!)
        request.httpMethod = "POST"
        request.setValue("application/json", forHTTPHeaderField: "Content-Type")
        
        let payload = [
            "userName": userName,
            "password": password,
            "deviceToken": deviceToken,
            "hardwareFingerprint": fingerprint
        ]
        
        request.httpBody = try JSONSerialization.data(withJSONObject: payload)
        
        let (data, response) = try await URLSession.shared.data(for: request)
        
        guard let httpResponse = response as? HTTPURLResponse else {
            throw APIError.invalidResponse
        }
        
        switch httpResponse.statusCode {
        case 200:
            let authResponse = try JSONDecoder().decode(AuthResponse.self, from: data)
            try storeToken(authResponse.accessToken)
            return authResponse
        case 401:
            throw APIError.invalidCredentials
        case 429:
            throw APIError.tooManyAttempts
        default:
            throw APIError.serverError
        }
    }
    
    static func getConfig(terminalId: String) async throws -> ConfigResponse {
        guard let token = try retrieveToken() else {
            throw APIError.noToken
        }
        
        let endpoint = "http://merchant-config:44301/api/merchantconfiguration/\(terminalId)/softpos-config"
        var request = URLRequest(url: URL(string: endpoint)!)
        request.httpMethod = "GET"
        request.setValue("Bearer \(token)", forHTTPHeaderField: "Authorization")
        
        let (data, response) = try await URLSession.shared.data(for: request)
        
        guard (response as? HTTPURLResponse)?.statusCode == 200 else {
            throw APIError.configFailed
        }
        
        return try JSONDecoder().decode(ConfigResponse.self, from: data)
    }
}
```

---

## 📱 Example Implementation (Kotlin)

```kotlin
import kotlinx.coroutines.*
import retrofit2.http.*
import com.google.gson.annotations.SerializedName

interface SoftPOSApi {
    @POST("/api/auth/softpos/login")
    suspend fun login(@Body request: LoginRequest): AuthResponse
    
    @GET("/api/merchantconfiguration/{terminalId}/softpos-config")
    suspend fun getConfig(
        @Path("terminalId") terminalId: String,
        @Header("Authorization") token: String
    ): ConfigResponse
}

data class LoginRequest(
    val userName: String,
    val password: String,
    val deviceToken: String,
    val hardwareFingerprint: String
)

data class AuthResponse(
    val accessToken: String,
    val expiresIn: Int,
    val tokenType: String,
    val hasAccess: Boolean,
    val isFirstLogin: Boolean
)

// Usage
viewModelScope.launch {
    try {
        val authResponse = api.login(
            LoginRequest(
                userName = "john.doe",
                password = "password123",
                deviceToken = getDeviceToken(),
                hardwareFingerprint = generateFingerprint()
            )
        )
        secureStorage.saveToken(authResponse.accessToken)
    } catch (e: Exception) {
        handleError(e)
    }
}
```

---

## 🎯 Postman Collection

Save as `softpos-collection.json` and import into Postman:

```json
{
  "info": {
    "name": "CMIBills SoftPOS API",
    "version": "1.0"
  },
  "item": [
    {
      "name": "Login",
      "request": {
        "method": "POST",
        "header": [
          {
            "key": "Content-Type",
            "value": "application/json"
          }
        ],
        "url": {
          "raw": "http://auth-server:44306/api/auth/softpos/login",
          "protocol": "http",
          "host": ["auth-server"],
          "port": "44306",
          "path": ["api", "auth", "softpos", "login"]
        },
        "body": {
          "mode": "raw",
          "raw": "{\n  \"userName\": \"john.doe\",\n  \"password\": \"password123\",\n  \"deviceToken\": \"550e8400-e29b-41d4-a716-446655440000\",\n  \"hardwareFingerprint\": \"a665a45920422f9d417e4867efdc4fb8a04a1f3fff1fa07e998e86f7f7a27ae3\"\n}"
        }
      }
    },
    {
      "name": "Get Config",
      "request": {
        "method": "GET",
        "header": [
          {
            "key": "Authorization",
            "value": "Bearer {{accessToken}}"
          }
        ],
        "url": {
          "raw": "http://merchant-config:44301/api/merchantconfiguration/550e8400-e29b-41d4-a716-446655440000/softpos-config",
          "protocol": "http",
          "host": ["merchant-config"],
          "port": "44301",
          "path": ["api", "merchantconfiguration", "550e8400-e29b-41d4-a716-446655440000", "softpos-config"]
        }
      }
    }
  ]
}
```

---

## ✅ Pre-Integration Checklist

- [ ] Understand token lifecycle (15 min TTL)
- [ ] Implement secure token storage
- [ ] Test login with test account
- [ ] Test config fetch with valid token
- [ ] Implement error handling (401, 403, 404)
- [ ] Test network timeout scenarios
- [ ] Verify payment method display logic
- [ ] Test offline caching
- [ ] Load test with concurrent users
- [ ] Security review (HTTPS, encryption, etc.)
- [ ] Performance profiling
- [ ] Production readiness review

---

**Keep this handy!** 📌

Questions? Check the full integration guide: `MOBILE_INTEGRATION_GUIDE.md`
