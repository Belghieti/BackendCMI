# Testing Strategy - CMI Bills

**Responsable:** Badre Zouiri  
**QA Lead:** [QA Team Lead]

## Vue d'ensemble

Stratégie de test complète pour assurer la qualité, sécurité et performance de la plateforme CMI Bills.

## Test Pyramid

```
        🔺 E2E Tests (5% - 50 tests)
       🔻🔺 Integration Tests (15% - 150 tests)  
      🔻🔻🔺 Unit Tests (80% - 800+ tests)
```

### Rationale
- **Unit Tests (80%)** - Rapides, feedback immédiat, coverage métier
- **Integration Tests (15%)** - Services interaction, database, external APIs  
- **E2E Tests (5%)** - User journeys critiques, UI automation

## Testing Standards

### Coverage Requirements
| Component | Minimum Coverage | Target |
|-----------|-----------------|--------|
| **Services métier** (Payment, POS Auth) | 90% | 95% |
| **Services configuration** (Merchant Config) | 85% | 90% |
| **Controllers** | 80% | 85% |
| **Domain Services** | 95% | 98% |
| **Global** | 80% | 85% |

### Quality Gates
```yaml
# Coverage gates dans CI/CD
quality_gates:
  coverage:
    minimum: 80%
    target: 85%
  security:
    vulnerabilities_high: 0
    vulnerabilities_medium: 0
  performance:
    response_time_p95: 3000ms
    throughput_min: 100_rps
```

## Unit Tests

### Framework et Tools
- **xUnit** - Test framework principal
- **Moq** - Mocking framework  
- **FluentAssertions** - Assertions expressives
- **AutoFixture** - Test data generation
- **Testcontainers** - Database tests avec containers

### Standards Unit Tests
```csharp
public class PaymentsAppServiceTests : CMIBillsTestBase
{
    private readonly PaymentsAppService _paymentsAppService;
    private readonly Mock<IPaymentRepository> _mockPaymentRepository;
    private readonly Mock<ICmiGatewayService> _mockGatewayService;

    public PaymentsAppServiceTests()
    {
        _mockPaymentRepository = new Mock<IPaymentRepository>();
        _mockGatewayService = new Mock<ICmiGatewayService>();
        _paymentsAppService = new PaymentsAppService(
            _mockPaymentRepository.Object,
            _mockGatewayService.Object
        );
    }

    [Fact]
    public async Task InitiatePayment_Should_Return_Valid_Reference_When_Input_Valid()
    {
        // Arrange
        var input = PaymentTestData.GetValidInitiatePaymentDto();
        _mockPaymentRepository.Setup(x => x.InsertAsync(It.IsAny<Payment>(), true))
            .ReturnsAsync(PaymentTestData.GetValidPayment());

        // Act
        var result = await _paymentsAppService.InitiatePaymentAsync(input);

        // Assert  
        result.Should().NotBeNull();
        result.PaymentReference.Should().StartWith("PAY_");
        result.ExpirationTime.Should().BeAfter(Clock.Now);
        
        // Verify dependencies called
        _mockPaymentRepository.Verify(x => x.InsertAsync(It.IsAny<Payment>(), true), Times.Once);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-100)]
    [InlineData(1000000)]
    public async Task InitiatePayment_Should_Throw_When_Amount_Invalid(decimal invalidAmount)
    {
        // Arrange
        var input = PaymentTestData.GetValidInitiatePaymentDto();
        input.Amount = invalidAmount;

        // Act & Assert
        var exception = await Assert.ThrowsAsync<BusinessException>(
            () => _paymentsAppService.InitiatePaymentAsync(input)
        );
        
        exception.Code.Should().Be("INVALID_AMOUNT");
    }
}
```

### Test Data Management
```csharp
// Test data builders avec Factory pattern
public static class PaymentTestData
{
    public static InitiatePaymentDto GetValidInitiatePaymentDto()
    {
        return new InitiatePaymentDto
        {
            Amount = 125.50m,
            Currency = "MAD",
            BillReference = "FACT_ONEE_TEST_001",
            TerminalId = "TPE_TEST_001"
        };
    }

    public static Payment GetValidPayment()
    {
        return new Payment
        {
            Id = Guid.NewGuid(),
            Reference = "PAY_TEST_001",
            Amount = 125.50m,
            Status = PaymentStatus.Initiated,
            CreationTime = Clock.Now
        };
    }
}
```

## Integration Tests

### Database Integration Tests
```csharp
public class PaymentRepositoryTests : CMIBillsTestBase<PaymentTestModule>
{
    private readonly IPaymentRepository _paymentRepository;

    public PaymentRepositoryTests()
    {
        _paymentRepository = GetRequiredService<IPaymentRepository>();
    }

    [Fact]
    public async Task Should_Save_And_Retrieve_Payment()
    {
        // Arrange
        var payment = PaymentTestData.GetValidPayment();

        // Act
        await _paymentRepository.InsertAsync(payment);
        await UnitOfWorkManager.Current.SaveChangesAsync();
        
        var retrieved = await _paymentRepository.GetAsync(payment.Id);

        // Assert
        retrieved.Should().NotBeNull();
        retrieved.Amount.Should().Be(payment.Amount);
        retrieved.Reference.Should().Be(payment.Reference);
    }
}
```

### API Integration Tests
```csharp
public class PaymentControllerIntegrationTests : CMIBillsWebTestBase<PaymentTestModule>
{
    [Fact]
    public async Task POST_Payment_Initiate_Should_Return_201_When_Valid()
    {
        // Arrange
        var request = PaymentTestData.GetValidInitiatePaymentDto();

        // Act
        var response = await Client.PostAsync("/api/payment/initiate", 
            new StringContent(JsonSerializer.Serialize(request), Encoding.UTF8, "application/json"));

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Created);
        
        var result = JsonSerializer.Deserialize<InitiatePaymentResultDto>(
            await response.Content.ReadAsStringAsync());
        result.PaymentReference.Should().NotBeEmpty();
    }
}
```

### External Service Integration Tests
```csharp
public class CmiGatewayIntegrationTests : CMIBillsTestBase
{
    [Fact]
    [Trait("Category", "Integration")]
    public async Task CMI_Gateway_Should_Process_Authorization_Request()
    {
        // Test réel avec CMI Gateway en staging
        var gatewayService = GetRequiredService<ICmiGatewayService>();
        
        var authRequest = new AuthorizationRequest
        {
            Amount = 1.00m, // Test amount
            CardNumber = "4111111111111111", // Test card
            ExpiryDate = "1225",
            CVV = "123"
        };

        var result = await gatewayService.AuthorizeAsync(authRequest);
        
        result.Should().NotBeNull();
        result.ResponseCode.Should().Be("00"); // Approved
    }
}
```

## E2E Tests

### Framework: Playwright
```csharp
public class PaymentE2ETests : PlaywrightTestBase
{
    [Test]
    public async Task Complete_Payment_Flow_ONEE_Bill()
    {
        // Test complet: Login → Scan QR → Select Method → Pay → Receipt
        await Page.GotoAsync("https://staging.cmibills.ma");
        
        // Login agent  
        await Page.FillAsync("#username", "agent.test@onee.ma");
        await Page.FillAsync("#password", "Test123!");
        await Page.ClickAsync("#login-btn");
        
        // Scan QR code facture ONEE
        await Page.ClickAsync("#scan-qr-btn");
        await Page.FillAsync("#manual-ref", "FACT_ONEE_E2E_TEST_001");
        await Page.ClickAsync("#validate-btn");
        
        // Vérifier montant affiché
        var amount = await Page.TextContentAsync("#amount-display");
        amount.Should().Contain("125,50 MAD");
        
        // Sélectionner méthode paiement
        await Page.ClickAsync("#method-card");
        
        // Confirmation paiement  
        await Page.ClickAsync("#confirm-payment");
        
        // Attendre processing
        await Page.WaitForSelectorAsync("#payment-success", new() { Timeout = 30000 });
        
        // Vérifier reçu généré
        var receipt = await Page.TextContentAsync("#receipt-content");
        receipt.Should().Contain("ONEE");
        receipt.Should().Contain("125,50");
        
        // Screenshot pour evidence
        await Page.ScreenshotAsync(new() { Path = "e2e-evidence/payment-success.png" });
    }
}
```

### Test Scenarios E2E Critiques
1. **Payment Flow ONEE** - Paiement facture électricité complète
2. **TPE Registration** - Référencement nouveau terminal
3. **Multi-method Selection** - Sélection parmi plusieurs méthodes  
4. **Error Handling** - Gestion erreurs réseau/gateway
5. **Theme Application** - Personnalisation UI créancier
6. **Admin Workflows** - Configuration PDV/TPE via backoffice

## Performance Tests

### Load Testing - K6
```javascript
// performance-tests/payment-load.js
import http from 'k6/http';
import { check, sleep } from 'k6';

export let options = {
  stages: [
    { duration: '5m', target: 100 },   // Ramp up
    { duration: '10m', target: 500 },  // Normal load  
    { duration: '5m', target: 1000 },  // Peak load
    { duration: '10m', target: 1000 }, // Sustain peak
    { duration: '5m', target: 0 },     // Ramp down
  ],
  thresholds: {
    http_req_duration: ['p(95)<3000'],  // 95% under 3s
    http_req_failed: ['rate<0.01'],     // <1% errors
  },
};

export default function() {
  let payload = JSON.stringify({
    amount: 100.50,
    currency: 'MAD',
    billReference: `FACT_LOAD_${Math.random()}`,
    terminalId: 'TPE_LOAD_001'
  });

  let response = http.post(
    'https://staging.cmibills.ma/api/payment/initiate',
    payload,
    { headers: { 'Content-Type': 'application/json' } }
  );

  check(response, {
    'status is 200': (r) => r.status === 200,
    'response time < 3s': (r) => r.timings.duration < 3000,
    'payment reference returned': (r) => JSON.parse(r.body).paymentReference !== undefined,
  });

  sleep(1);
}
```

### Stress Testing
```bash
# Run stress tests
k6 run performance-tests/payment-stress.js

# Database stress test
./scripts/db-stress-test.ps1 --service=payment --duration=30m

# Memory leak detection
./scripts/memory-test.ps1 --service=payment --duration=2h
```

## Security Testing

### SAST (Static Application Security Testing)
```yaml
# .github/workflows/security-scan.yml
name: Security Scan
on: [push, pull_request]

jobs:
  sast:
    runs-on: ubuntu-latest
    steps:
      - uses: actions/checkout@v3
      - name: SonarQube Scan
        uses: sonarqube-quality-gate-action@master
        with:
          scanMetadataReportFile: target/sonar/report-task.txt
      - name: Security Code Scan
        run: |
          dotnet tool install --global security-code-scan
          security-code-scan services/payment/
```

### DAST (Dynamic Application Security Testing)
```bash
# OWASP ZAP automated scan
docker run -t owasp/zap2docker-stable zap-api-scan.py \
  -t https://staging.cmibills.ma/api/openapi.json \
  -f openapi

# Custom security tests
./scripts/security-tests.ps1 --target=staging
```

## Test Environments

### Local Development
```bash
# Setup test environment
./scripts/setup-test-env.ps1

# Run all tests
dotnet test --configuration Release --collect:"XPlat Code Coverage"

# Generate coverage report
reportgenerator -reports:**/coverage.cobertura.xml -targetdir:coverage-report
```

### Staging Environment
- **URL:** https://staging.cmibills.ma
- **Database:** PostgreSQL staging cluster
- **Test Data:** Refreshed nightly from production anonymized
- **External APIs:** CMI Gateway staging endpoints

### Production Testing
- **Smoke Tests:** Post-deployment validation
- **Canary Deployment:** Gradual rollout with monitoring
- **Performance Monitoring:** Real-time metrics during deployment

## CI/CD Integration

### Pipeline Testing Gates
```yaml
# Azure DevOps pipeline
stages:
  - stage: Build
    jobs:
      - job: Build_and_Unit_Tests
        steps:
          - task: DotNetCoreCLI@2
            displayName: 'dotnet test'
            inputs:
              command: 'test'
              arguments: '--configuration Release --collect:"XPlat Code Coverage"'
  
  - stage: Integration_Tests
    dependsOn: Build
    jobs:
      - job: Database_Integration
      - job: API_Integration  
      - job: External_Services_Integration
      
  - stage: Security_Tests
    dependsOn: Integration_Tests
    jobs:
      - job: SAST_Scan
      - job: Dependency_Check
      - job: Container_Security_Scan
      
  - stage: Performance_Tests
    dependsOn: Security_Tests
    condition: eq(variables['Build.SourceBranch'], 'refs/heads/main')
    jobs:
      - job: Load_Testing
      - job: Stress_Testing
```

### Test Reporting
- **Coverage Reports:** Azure DevOps Code Coverage
- **Test Results:** xUnit results with trending
- **Performance:** K6 results integration
- **Security:** SonarQube security hotspots

## Test Data Management

### Test Data Strategy
```sql
-- Test data refresh (staging environment)  
-- Anonymized production data refresh nightly

TRUNCATE TABLE payments, transactions CASCADE;

INSERT INTO test_creditors (id, name, code) VALUES
  ('ONEE_TEST_001', 'ONEE Test Environment', 'ONEE_TEST'),
  ('CNSS_TEST_001', 'CNSS Test Environment', 'CNSS_TEST');

INSERT INTO test_terminals (id, serial_number, pdv_code, status) VALUES
  ('TPE_TEST_001', 'TEST123456789', 'PDV_TEST_001', 'active'),
  ('TPE_TEST_002', 'TEST987654321', 'PDV_TEST_002', 'active');

INSERT INTO test_bills (reference, amount, creditor_id, status) VALUES  
  ('FACT_ONEE_TEST_001', 125.50, 'ONEE_TEST_001', 'unpaid'),
  ('COTIS_CNSS_TEST_001', 2500.00, 'CNSS_TEST_001', 'unpaid');
```

### Mock Services
```csharp
// Mock CMI Gateway pour tests
public class MockCmiGatewayService : ICmiGatewayService
{
    public async Task<AuthorizationResponse> AuthorizeAsync(AuthorizationRequest request)
    {
        // Simulate different scenarios based on amount
        if (request.Amount == 1.01m) return new AuthorizationResponse { Code = "05", Message = "Declined" };
        if (request.Amount == 1.02m) throw new TimeoutException("Gateway timeout");
        
        return new AuthorizationResponse 
        { 
            Code = "00", 
            Message = "Approved",
            AuthorizationCode = $"AUTH{Random.Next(100000, 999999)}"
        };
    }
}
```

## Test Automation

### Continuous Testing
- **Unit Tests:** Chaque commit/PR
- **Integration Tests:** Daily sur develop branch  
- **E2E Tests:** Pre-release et nightly sur staging
- **Performance Tests:** Weekly et pre-release
- **Security Tests:** Daily SAST, weekly DAST

### Test Environments Management
```bash
# Setup isolated test environment
./scripts/create-test-env.ps1 --name=feature-branch-123

# Run full test suite
./scripts/run-all-tests.ps1 --environment=test-123

# Cleanup after tests  
./scripts/cleanup-test-env.ps1 --name=feature-branch-123
```

## Failure Analysis

### Test Failure Investigation
1. **Immediate:** Check CI/CD logs for obvious issues
2. **Reproduce Locally:** Clone failure conditions
3. **Isolate Issue:** Unit vs Integration vs Environment
4. **Root Cause Analysis:** 5 Whys methodology
5. **Fix and Verify:** Implement fix with additional test coverage

### Flaky Tests Management  
```bash
# Identify flaky tests
./scripts/flaky-test-analysis.ps1 --runs=50

# Quarantine flaky tests
[Fact(Skip = "Flaky test - Issue #123")]
public async Task Sometimes_Failing_Test() { ... }
```

## Metrics and KPIs

### Test Metrics Tracked
- **Execution Time:** Total test suite runtime
- **Flakiness Rate:** % tests failing intermittently  
- **Coverage Trend:** Evolution coverage over time
- **Defect Escape Rate:** Bugs found in production
- **Test ROI:** Bugs caught vs test maintenance cost

### Quality Metrics
```
Target KPIs (Quarterly Review):
├── Test Coverage: >85% maintenu
├── Build Success Rate: >95%
├── Test Execution Time: <30min full suite
├── Flaky Test Rate: <2%
├── Production Defects: <5 par release
└── Security Vulnerabilities: 0 high/critical
```

---

**Testing Strategy CMI Bills**  
**Responsable:** Badre Zouiri  
**Review Schedule:** Quarterly  
**Dernière mise à jour:** 04/09/2025




