# TPE Configuration Retrieval from Database

## Overview

This document outlines the strategy for retrieving the complete Terminal de Paiement Électronique (TPE) configuration from the database. The goal is to reconstruct a comprehensive configuration object that mirrors the structure of `tpe_payment_config_mock.json`, using data distributed across several related entities.

## Database Entities and Relationships

The TPE configuration data is stored across the following main entities within the `CMIBills.TpeConfiguration` module:

1.  **`TpeConfiguration` (Main Entity)**
    *   **Description**: This is the central entity, representing the core configuration for a specific TPE terminal.
    *   **Key Identifier**: `TerminalId` (string) - This will be the primary lookup key.
    *   **Relationships**:
        *   **One-to-One with `TpePushConfiguration`**: A `TpeConfiguration` has one associated `TpePushConfiguration`.
        *   **One-to-One with `TpeSecurityConfiguration`**: A `TpeConfiguration` has one associated `TpeSecurityConfiguration`.
        *   **One-to-One with `TpePrintingConfiguration`**: A `TpeConfiguration` has one associated `TpePrintingConfiguration`.
        *   **One-to-One with `TpeNetworkConfiguration`**: A `TpeConfiguration` has one associated `TpeNetworkConfiguration`.
        *   **One-to-One with `TpeComplianceConfiguration`**: A `TpeConfiguration` has one associated `TpeComplianceConfiguration`.
        *   **One-to-Many with `TpeConfigurationPaymentMethod`**: A `TpeConfiguration` can have multiple `TpeConfigurationPaymentMethod` entries.

2.  **`TpePushConfiguration`**
    *   **Description**: Stores settings related to push notifications for the TPE.
    *   **Relationship**: Linked to `TpeConfiguration` via `TpeConfigurationId`.

3.  **`TpeSecurityConfiguration`**
    *   **Description**: Stores security parameters like encryption, key rotation, and session management.
    *   **Relationship**: Linked to `TpeConfiguration` via `TpeConfigurationId`.

4.  **`TpePrintingConfiguration`**
    *   **Description**: Stores settings for ticket printing.
    *   **Relationship**: Linked to `TpeConfiguration` via `TpeConfigurationId`.

5.  **`TpeNetworkConfiguration`**
    *   **Description**: Stores network connectivity settings (endpoints, timeouts, etc.).
    *   **Relationship**: Linked to `TpeConfiguration` via `TpeConfigurationId`.

6.  **`TpeComplianceConfiguration`**
    *   **Description**: Stores regulatory compliance information.
    *   **Relationship**: Linked to `TpeConfiguration` via `TpeConfigurationId`.

7.  **`TpeConfigurationPaymentMethod`**
    *   **Description**: Stores details for each enabled payment method for the TPE, including limits and commission.
    *   **Relationship**: Linked to `TpeConfiguration` via `TpeConfigurationId`.

## Retrieval Strategy

To obtain the complete TPE configuration, the following steps should be implemented in the controller logic:

1.  **Input Parameter**: The controller method will accept `terminalId` as a string parameter.

2.  **Query `TpeConfiguration`**:
    *   Use a repository or `DbContext` to query the `TpeConfiguration` entity based on the provided `terminalId`.

3.  **Eager Loading for One-to-One Relationships**:
    *   To efficiently retrieve all related configurations in a single database query, use eager loading (e.g., `Include` in Entity Framework Core) for the following navigation properties of `TpeConfiguration`:
        *   `PushConfiguration`
        *   `SecurityConfiguration`
        *   `PrintingConfiguration`
        *   `NetworkConfiguration`
        *   `ComplianceConfiguration`

4.  **Eager Loading for One-to-Many Relationship**:
    *   Also, eagerly load the `PaymentMethods` collection associated with the `TpeConfiguration`.

5.  **Handling `CreditorConfig` and `TpeInfo`**:
    *   The `creditor_config` section in the desired output JSON (`tpe_payment_config_mock.json`) contains information that is likely stored in a separate `MerchantConfiguration` service or a `Biller` entity.
        *   We will need to integrate with the `MerchantConfiguration` service (or directly query its related entities if possible within the same context) to fetch `Merchant`, `PointOfSale`, and `Biller` (creditor) information.
        *   Specifically, `TpeConfiguration` has `PdvId` and `BillerId` which can be used to link to the `MerchantConfiguration` service's entities (e.g., `PointsOfServices` and `Billers`).
    *   The `tpe_info` section in the mock JSON contains `terminal_id`, `serial_number`, `mac_address`, `model`, `firmware_version`, `last_config_update`, and `status`. Some of these fields are directly available in `TpeConfiguration` (`TerminalId`, `LastConfigUpdate`, `Status`). Other details like `serial_number`, `mac_address`, `model`, and `firmware_version` would likely come from a `POSAuthentication.Terminals` service. We would need to interact with that service using the `TerminalId` to enrich the `tpe_info` section.

6.  **Data Mapping**:
    *   Once all necessary data is retrieved from `TpeConfiguration` and its related entities, and potentially from `MerchantConfiguration` and `POSAuthentication` services, it needs to be mapped to a new DTO structure that exactly matches the `tpe_payment_config_mock.json` output.
    *   This DTO should contain nested objects for `tpe_info`, `push_configuration`, `payment_methods`, `security_config`, `printing_config`, `creditor_config`, `network_config`, `compliance`, and `maintenance` as defined in `documentation_configuration_tpe 1 (1).md`.

## Example Data Flow (Conceptual)

```
[Client Request: GET /api/tpe-configuration/{terminalId}]
    ↓
[TpeConfigurationController.GetTpeConfiguration(terminalId)]
    ↓
    // 1. Fetch primary TPE configuration and related entities
    dbContext.TpeConfigurations
        .Include(t => t.PushConfiguration)
        .Include(t => t.SecurityConfiguration)
        .Include(t => t.PrintingConfiguration)
        .Include(t => t.NetworkConfiguration)
        .Include(t => t.ComplianceConfiguration)
        .Include(t => t.PaymentMethods)
        .FirstOrDefault(t => t.TerminalId == terminalId)
    // Result: tpeConfig (with all related entities loaded)

    // 2. Fetch Merchant/Biller details (from MerchantConfiguration service)
    //    Using tpeConfig.PdvId and tpeConfig.BillerId
    //    Example (assuming an IMerchantConfigurationService):
    //    var merchantInfo = await _merchantConfigService.GetMerchantInfoByPdvId(tpeConfig.PdvId);
    //    var billerInfo = await _merchantConfigService.GetBillerInfoById(tpeConfig.BillerId);

    // 3. Fetch Terminal details (from POSAuthentication service)
    //    Using tpeConfig.TerminalId
    //    Example (assuming an IPOSAuthenticationService):
    //    var terminalDetails = await _posAuthService.GetTerminalDetails(tpeConfig.TerminalId);


    // 4. Map retrieved data to the desired output DTO (e.g., TpeConfigurationResponseDto)
    //    - Populate tpe_info from tpeConfig and terminalDetails
    //    - Populate push_configuration from tpeConfig.PushConfiguration
    //    - Populate payment_methods from tpeConfig.PaymentMethods
    //    - Populate security_config from tpeConfig.SecurityConfiguration
    //    - Populate printing_config from tpeConfig.PrintingConfiguration
    //    - Populate creditor_config from billerInfo and other related data
    //    - Populate network_config from tpeConfig.NetworkConfiguration
    //    - Populate compliance from tpeConfig.ComplianceConfiguration
    //    - Populate maintenance from tpeConfig.Maintenance (if separate entity or derived)
    //    - Populate metadata with current timestamp and API version

    // Result: TpeConfigurationResponseDto instance
    ↓
[Return TpeConfigurationResponseDto]
```

## Considerations for `creditor_config` and `tpe_info`

Since the `creditor_config` and `tpe_info` sections contain data that is likely managed by other services (e.g., `MerchantConfiguration` and `POSAuthentication`), the controller will need to either:

*   **Directly query** the entities belonging to those services if they are accessible within the current `DbContext` or through a shared database.
*   **Call application services** (AppServices) from those respective services to retrieve the necessary data. This is generally the preferred approach for maintaining separation of concerns in a microservices architecture.

For the purpose of this task, we will assume the necessary services or repositories exist to fetch this external information. If direct database access is required, we will need to identify the relevant tables and columns in those services.

## Next Steps

1.  Identify concrete entities/tables in `MerchantConfiguration` and `POSAuthentication` services that hold `merchant_id`, `merchant_name`, `pdv_id`, `pdv_name`, `affiliation_date`, `serial_number`, `mac_address`, `model`, `firmware_version`.
    *   **`TpeConfiguration.TerminalId`**: Direct match for `tpe_info.terminal_id`.
    *   **`POSAuthentication.Terminals.Terminal`**:
        *   `SerialNumber` -> `tpe_info.serial_number`
        *   `MacAddress` -> `tpe_info.mac_address`
        *   `TerminalModelId` (foreign key) -> Link to `MerchantConfiguration.TerminalModels.TerminalModel` for `tpe_info.model`.
        *   `firmware_version`: Not directly found in entities. Will be a placeholder for now, or derived from `TerminalModel` or `DeviceCharacteristicsDto` in a later stage.
    *   **`MerchantConfiguration.TerminalModels.TerminalModel`**:
        *   `ModelName` -> `tpe_info.model`.
    *   **`TpeConfiguration.PdvId`**: Direct match for `tpe_info.merchant_affiliation.pdv_id`.
    *   **`MerchantConfiguration.PointsOfServices.PointsOfService`**:
        *   `Name` (of `PointsOfService` with `Id == TpeConfiguration.PdvId`) -> `tpe_info.merchant_affiliation.pdv_name`.
    *   **`TpeConfiguration.BillerId`**: Direct match for `creditor_config.creditor_id` (from `Biller.Id`).
    *   **`MerchantConfiguration.Billers.Biller`**:
        *   `ActorId` (foreign key) -> Link to `MerchantConfiguration.Actors.Actor` for `creditor_config.creditor_name` and `creditor_config.creditor_short_name`.
    *   **`MerchantConfiguration.Actors.Actor`**:
        *   `Name` -> `creditor_config.creditor_name`.
        *   `Code` -> `creditor_config.creditor_short_name`.
    *   `logo_url`: Not directly found in entities. Will be a placeholder for now, or managed by a separate asset service.
2.  Define the new TPE configuration DTOs that precisely match the `tpe_payment_config_mock.json` structure.
3.  Implement the new TPE configuration controller.
