using System;
using System.Collections.Generic;

namespace CMIBills.MerchantConfiguration.Tests.Compliance;

/// <summary>
/// Configuration des tests de conformité pour le service Merchant Configuration
/// Définit les paramètres et configurations spécifiques aux tests de conformité
/// </summary>
public static class ComplianceTestConfiguration
{
    /// <summary>
    /// Configuration des tests de conformité GDPR
    /// </summary>
    public static class GdprCompliance
    {
        public const int DataRetentionDays = 1095; // 3 years
        public const int AuditLogRetentionDays = 2555; // 7 years
        public const int ConsentValidityDays = 365;
        public const int DataPortabilityDays = 30;
        public const int DataErasureDays = 30;
        public const int DataRectificationDays = 30;

        public static readonly string[] GdprRights = {
            "RightToAccess",
            "RightToRectification",
            "RightToErasure",
            "RightToRestrictProcessing",
            "RightToDataPortability",
            "RightToObject",
            "RightToWithdrawConsent"
        };

        public static readonly string[] PersonalDataCategories = {
            "IdentityData",
            "ContactData",
            "FinancialData",
            "BiometricData",
            "HealthData",
            "LocationData",
            "BehavioralData",
            "TechnicalData"
        };

        public static readonly string[] DataProcessingPurposes = {
            "ServiceProvision",
            "PaymentProcessing",
            "UserAuthentication",
            "FraudPrevention",
            "Compliance",
            "Analytics",
            "Marketing",
            "CustomerSupport"
        };

        public static readonly string[] DataProcessingBases = {
            "Consent",
            "Contract",
            "LegalObligation",
            "VitalInterests",
            "PublicTask",
            "LegitimateInterests"
        };

        public const int MaxDataProcessingTimeMinutes = 5;
        public const int MaxDataTransferTimeMinutes = 10;
        public const int MaxDataErasureTimeMinutes = 15;
        public const int MaxDataPortabilityTimeMinutes = 20;
    }

    /// <summary>
    /// Configuration des tests de conformité PCI DSS
    /// </summary>
    public static class PciDssCompliance
    {
        public const int DataRetentionDays = 365;
        public const int AuditLogRetentionDays = 1095; // 3 years
        public const int VulnerabilityScanDays = 90;
        public const int PenetrationTestDays = 365;
        public const int SecurityAssessmentDays = 365;

        public static readonly string[] PciDssRequirements = {
            "Requirement1_InstallAndMaintainFirewall",
            "Requirement2_DoNotUseVendorDefaults",
            "Requirement3_ProtectStoredCardholderData",
            "Requirement4_EncryptTransmission",
            "Requirement5_UseAntivirus",
            "Requirement6_DevelopSecureSystems",
            "Requirement7_RestrictAccess",
            "Requirement8_AssignUniqueId",
            "Requirement9_RestrictPhysicalAccess",
            "Requirement10_TrackAndMonitor",
            "Requirement11_RegularlyTestSecurity",
            "Requirement12_MaintainSecurityPolicy"
        };

        public static readonly string[] CardholderDataElements = {
            "PrimaryAccountNumber",
            "CardholderName",
            "ExpirationDate",
            "ServiceCode",
            "MagneticStripeData",
            "ChipData",
            "PIN",
            "CVV",
            "CVC",
            "CID"
        };

        public static readonly string[] SensitiveAuthenticationData = {
            "FullMagneticStripeData",
            "ChipData",
            "PIN",
            "CVV",
            "CVC",
            "CID",
            "PINBlock",
            "KeyManagementData"
        };

        public const int MaxCardholderDataRetentionDays = 365;
        public const int MaxSensitiveDataRetentionDays = 0; // Not allowed to store
        public const int MaxEncryptionKeyRotationDays = 90;
        public const int MaxAccessLogRetentionDays = 1095; // 3 years
    }

    /// <summary>
    /// Configuration des tests de conformité SOX
    /// </summary>
    public static class SoxCompliance
    {
        public const int AuditLogRetentionDays = 2555; // 7 years
        public const int FinancialDataRetentionDays = 2555; // 7 years
        public const int ControlDocumentationRetentionDays = 2555; // 7 years
        public const int AuditTrailRetentionDays = 2555; // 7 years

        public static readonly string[] SoxControls = {
            "ControlEnvironment",
            "RiskAssessment",
            "ControlActivities",
            "InformationAndCommunication",
            "Monitoring"
        };

        public static readonly string[] FinancialDataCategories = {
            "Revenue",
            "Expenses",
            "Assets",
            "Liabilities",
            "Equity",
            "CashFlow",
            "Investments",
            "Debt"
        };

        public static readonly string[] AuditTrailRequirements = {
            "UserIdentification",
            "Timestamp",
            "ActionPerformed",
            "DataBeforeChange",
            "DataAfterChange",
            "ReasonForChange",
            "ApprovalStatus"
        };

        public const int MaxFinancialDataProcessingTimeMinutes = 5;
        public const int MaxAuditTrailGenerationTimeMinutes = 1;
        public const int MaxControlValidationTimeMinutes = 10;
        public const int MaxComplianceReportingTimeMinutes = 30;
    }

    /// <summary>
    /// Configuration des tests de conformité HIPAA
    /// </summary>
    public static class HipaaCompliance
    {
        public const int HealthDataRetentionDays = 2555; // 7 years
        public const int AuditLogRetentionDays = 2555; // 7 years
        public const int BreachNotificationDays = 1;
        public const int PatientAccessDays = 30;

        public static readonly string[] HipaaRules = {
            "PrivacyRule",
            "SecurityRule",
            "BreachNotificationRule",
            "EnforcementRule"
        };

        public static readonly string[] ProtectedHealthInformation = {
            "PatientName",
            "DateOfBirth",
            "SocialSecurityNumber",
            "MedicalRecordNumber",
            "HealthPlanNumber",
            "AccountNumber",
            "CertificateNumber",
            "VehicleIdentifier",
            "DeviceIdentifier",
            "WebURL",
            "IPAddress",
            "BiometricIdentifier",
            "FullFacePhoto",
            "AnyOtherUniqueIdentifyingNumber"
        };

        public static readonly string[] HipaaSafeguards = {
            "AdministrativeSafeguards",
            "PhysicalSafeguards",
            "TechnicalSafeguards"
        };

        public const int MaxHealthDataProcessingTimeMinutes = 5;
        public const int MaxPatientAccessTimeMinutes = 10;
        public const int MaxBreachNotificationTimeHours = 24;
        public const int MaxDataEncryptionTimeMinutes = 2;
    }

    /// <summary>
    /// Configuration des tests de conformité ISO 27001
    /// </summary>
    public static class Iso27001Compliance
    {
        public const int SecurityPolicyReviewDays = 365;
        public const int RiskAssessmentDays = 365;
        public const int SecurityTrainingDays = 365;
        public const int IncidentResponseDays = 1;
        public const int BusinessContinuityDays = 365;

        public static readonly string[] Iso27001Controls = {
            "InformationSecurityPolicies",
            "OrganizationOfInformationSecurity",
            "HumanResourceSecurity",
            "AssetManagement",
            "AccessControl",
            "Cryptography",
            "PhysicalAndEnvironmentalSecurity",
            "OperationsSecurity",
            "CommunicationsSecurity",
            "SystemAcquisitionDevelopmentAndMaintenance",
            "SupplierRelationships",
            "InformationSecurityIncidentManagement",
            "InformationSecurityAspectsOfBusinessContinuityManagement",
            "Compliance"
        };

        public static readonly string[] SecurityAssets = {
            "InformationAssets",
            "SoftwareAssets",
            "PhysicalAssets",
            "Services",
            "People",
            "IntangibleAssets"
        };

        public static readonly string[] SecurityThreats = {
            "NaturalThreats",
            "HumanThreats",
            "EnvironmentalThreats",
            "TechnicalThreats",
            "OrganizationalThreats"
        };

        public const int MaxRiskAssessmentTimeMinutes = 60;
        public const int MaxIncidentResponseTimeMinutes = 30;
        public const int MaxSecurityTrainingTimeHours = 8;
        public const int MaxPolicyReviewTimeMinutes = 120;
    }

    /// <summary>
    /// Configuration des tests de conformité SOC 2
    /// </summary>
    public static class Soc2Compliance
    {
        public const int AuditLogRetentionDays = 2555; // 7 years
        public const int ControlTestingDays = 365;
        public const int RiskAssessmentDays = 365;
        public const int IncidentResponseDays = 1;
        public const int BusinessContinuityDays = 365;

        public static readonly string[] Soc2TrustPrinciples = {
            "Security",
            "Availability",
            "ProcessingIntegrity",
            "Confidentiality",
            "Privacy"
        };

        public static readonly string[] Soc2Controls = {
            "ControlEnvironment",
            "RiskAssessment",
            "ControlActivities",
            "InformationAndCommunication",
            "Monitoring"
        };

        public static readonly string[] Soc2Criteria = {
            "CC1_ControlEnvironment",
            "CC2_CommunicationAndInformation",
            "CC3_RiskAssessment",
            "CC4_MonitoringActivities",
            "CC5_ControlActivities",
            "CC6_LogicalAndPhysicalAccessControls",
            "CC7_SystemOperations",
            "CC8_ChangeManagement",
            "CC9_RiskMitigation"
        };

        public const int MaxControlTestingTimeMinutes = 30;
        public const int MaxRiskAssessmentTimeMinutes = 60;
        public const int MaxIncidentResponseTimeMinutes = 30;
        public const int MaxBusinessContinuityTimeMinutes = 120;
    }

    /// <summary>
    /// Configuration des tests de conformité CCPA
    /// </summary>
    public static class CcpaCompliance
    {
        public const int DataRetentionDays = 1095; // 3 years
        public const int AuditLogRetentionDays = 2555; // 7 years
        public const int ConsumerRequestDays = 30;
        public const int DataPortabilityDays = 30;
        public const int DataErasureDays = 30;

        public static readonly string[] CcpaRights = {
            "RightToKnow",
            "RightToDelete",
            "RightToOptOut",
            "RightToNonDiscrimination",
            "RightToDataPortability"
        };

        public static readonly string[] PersonalInformationCategories = {
            "Identifiers",
            "PersonalRecords",
            "CommercialInformation",
            "BiometricInformation",
            "InternetActivity",
            "GeolocationData",
            "SensoryData",
            "ProfessionalInformation",
            "EducationInformation",
            "Inferences"
        };

        public static readonly string[] DataProcessingPurposes = {
            "ServiceProvision",
            "PaymentProcessing",
            "UserAuthentication",
            "FraudPrevention",
            "Compliance",
            "Analytics",
            "Marketing",
            "CustomerSupport"
        };

        public const int MaxConsumerRequestTimeMinutes = 10;
        public const int MaxDataPortabilityTimeMinutes = 20;
        public const int MaxDataErasureTimeMinutes = 15;
        public const int MaxOptOutTimeMinutes = 5;
    }

    /// <summary>
    /// Configuration des tests de conformité LGPD
    /// </summary>
    public static class LgpdCompliance
    {
        public const int DataRetentionDays = 1095; // 3 years
        public const int AuditLogRetentionDays = 2555; // 7 years
        public const int DataSubjectRequestDays = 30;
        public const int DataPortabilityDays = 30;
        public const int DataErasureDays = 30;

        public static readonly string[] LgpdRights = {
            "RightToAccess",
            "RightToRectification",
            "RightToErasure",
            "RightToRestrictProcessing",
            "RightToDataPortability",
            "RightToObject",
            "RightToWithdrawConsent"
        };

        public static readonly string[] PersonalDataCategories = {
            "IdentityData",
            "ContactData",
            "FinancialData",
            "BiometricData",
            "HealthData",
            "LocationData",
            "BehavioralData",
            "TechnicalData"
        };

        public static readonly string[] DataProcessingPurposes = {
            "ServiceProvision",
            "PaymentProcessing",
            "UserAuthentication",
            "FraudPrevention",
            "Compliance",
            "Analytics",
            "Marketing",
            "CustomerSupport"
        };

        public const int MaxDataSubjectRequestTimeMinutes = 10;
        public const int MaxDataPortabilityTimeMinutes = 20;
        public const int MaxDataErasureTimeMinutes = 15;
        public const int MaxConsentWithdrawalTimeMinutes = 5;
    }

    /// <summary>
    /// Configuration des tests de conformité PIPEDA
    /// </summary>
    public static class PipedaCompliance
    {
        public const int DataRetentionDays = 1095; // 3 years
        public const int AuditLogRetentionDays = 2555; // 7 years
        public const int IndividualRequestDays = 30;
        public const int DataPortabilityDays = 30;
        public const int DataErasureDays = 30;

        public static readonly string[] PipedaPrinciples = {
            "Accountability",
            "IdentifyingPurposes",
            "Consent",
            "LimitingCollection",
            "LimitingUseDisclosureAndRetention",
            "Accuracy",
            "Safeguards",
            "Openness",
            "IndividualAccess",
            "ChallengingCompliance"
        };

        public static readonly string[] PersonalInformationCategories = {
            "IdentityData",
            "ContactData",
            "FinancialData",
            "BiometricData",
            "HealthData",
            "LocationData",
            "BehavioralData",
            "TechnicalData"
        };

        public static readonly string[] DataProcessingPurposes = {
            "ServiceProvision",
            "PaymentProcessing",
            "UserAuthentication",
            "FraudPrevention",
            "Compliance",
            "Analytics",
            "Marketing",
            "CustomerSupport"
        };

        public const int MaxIndividualRequestTimeMinutes = 10;
        public const int MaxDataPortabilityTimeMinutes = 20;
        public const int MaxDataErasureTimeMinutes = 15;
        public const int MaxConsentWithdrawalTimeMinutes = 5;
    }

    /// <summary>
    /// Configuration des tests de conformité FERPA
    /// </summary>
    public static class FerpaCompliance
    {
        public const int EducationRecordRetentionDays = 2555; // 7 years
        public const int AuditLogRetentionDays = 2555; // 7 years
        public const int StudentRequestDays = 30;
        public const int RecordAmendmentDays = 30;
        public const int ConsentWithdrawalDays = 30;

        public static readonly string[] FerpaRights = {
            "RightToAccess",
            "RightToAmend",
            "RightToConsent",
            "RightToComplain",
            "RightToWithdrawConsent"
        };

        public static readonly string[] EducationRecordCategories = {
            "AcademicRecords",
            "DisciplinaryRecords",
            "FinancialRecords",
            "HealthRecords",
            "SpecialEducationRecords",
            "DirectoryInformation"
        };

        public static readonly string[] DirectoryInformation = {
            "StudentName",
            "Address",
            "TelephoneNumber",
            "EmailAddress",
            "DateOfBirth",
            "PlaceOfBirth",
            "HonorsAndAwards",
            "DatesOfAttendance",
            "GradeLevel",
            "EnrollmentStatus",
            "ParticipationInActivities",
            "WeightAndHeight",
            "Photograph"
        };

        public const int MaxStudentRequestTimeMinutes = 10;
        public const int MaxRecordAmendmentTimeMinutes = 20;
        public const int MaxConsentWithdrawalTimeMinutes = 5;
        public const int MaxComplaintResponseTimeMinutes = 30;
    }

    /// <summary>
    /// Configuration des tests de conformité COPPA
    /// </summary>
    public static class CoppaCompliance
    {
        public const int ChildDataRetentionDays = 365;
        public const int AuditLogRetentionDays = 2555; // 7 years
        public const int ParentalConsentDays = 30;
        public const int DataErasureDays = 30;
        public const int DataPortabilityDays = 30;

        public static readonly string[] CoppaRequirements = {
            "ParentalConsent",
            "DataMinimization",
            "DataSecurity",
            "DataRetention",
            "DataErasure",
            "DataPortability",
            "PrivacyPolicy",
            "DataBreachNotification"
        };

        public static readonly string[] ChildDataCategories = {
            "IdentityData",
            "ContactData",
            "LocationData",
            "BehavioralData",
            "TechnicalData",
            "BiometricData",
            "HealthData",
            "EducationData"
        };

        public static readonly string[] ParentalConsentMethods = {
            "WrittenConsent",
            "ElectronicConsent",
            "VerbalConsent",
            "VideoConsent",
            "DigitalSignature"
        };

        public const int MaxParentalConsentTimeMinutes = 10;
        public const int MaxDataErasureTimeMinutes = 15;
        public const int MaxDataPortabilityTimeMinutes = 20;
        public const int MaxDataBreachNotificationTimeHours = 24;
    }

    /// <summary>
    /// Configuration des tests de conformité générale
    /// </summary>
    public static class GeneralCompliance
    {
        public const int MaxDataProcessingTimeMinutes = 5;
        public const int MaxDataTransferTimeMinutes = 10;
        public const int MaxDataErasureTimeMinutes = 15;
        public const int MaxDataPortabilityTimeMinutes = 20;
        public const int MaxConsentWithdrawalTimeMinutes = 5;

        public static readonly string[] ComplianceAreas = {
            "DataProtection",
            "Privacy",
            "Security",
            "Audit",
            "Retention",
            "Access",
            "Portability",
            "Erasure",
            "Rectification",
            "Objection"
        };

        public static readonly string[] ComplianceMetrics = {
            "DataProcessingTime",
            "DataTransferTime",
            "DataErasureTime",
            "DataPortabilityTime",
            "ConsentWithdrawalTime",
            "AccessRequestTime",
            "RectificationTime",
            "ObjectionTime"
        };

        public static readonly string[] ComplianceReports = {
            "DataProcessingReport",
            "PrivacyImpactAssessment",
            "SecurityAssessment",
            "AuditReport",
            "ComplianceReport",
            "BreachReport",
            "RetentionReport",
            "AccessReport"
        };
    }
}
