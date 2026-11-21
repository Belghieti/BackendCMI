namespace CMIBills.Payment;

public static class PaymentErrorCodes
{
    // Payment Mode Errors
    public const string PAYMENT_MODE_NOT_ENABLED = "PAYMENT_MODE_NOT_ENABLED";
    public const string PAYMENT_AUTH_REQUIREMENT_NOT_SATISFIED = "PAYMENT_AUTH_REQUIREMENT_NOT_SATISFIED";

    /// <summary>
    /// Refused, and the caller is told WHICH factor to obtain. Both are additive: the opaque
    /// PAYMENT_AUTH_REQUIREMENT_NOT_SATISFIED remains the answer for an anonymous caller and for TPE
    /// builds that do not know these, so nothing deployed breaks. Both map to 401, exactly like the
    /// code they refine, so no status changes either.
    /// </summary>
    public const string PAYMENT_USER_AUTH_REQUIRED = "PAYMENT_USER_AUTH_REQUIRED";

    /// <summary>The device is provisioned but its session lapsed - re-login silently, do not prompt the operator.</summary>
    public const string PAYMENT_TERMINAL_SESSION_EXPIRED = "PAYMENT_TERMINAL_SESSION_EXPIRED";
    public const string PAYMENT_INVALID_METHOD = "PAYMENT_INVALID_METHOD";
    public const string PAYMENT_NO_METHODS_CONFIGURED = "PAYMENT_NO_METHODS_CONFIGURED";

    /// <summary>
    /// ADR-002 — the request named a payment method the platform cannot translate for the boundary it
    /// reached: not one of the internal codes <c>1</c>-<c>4</c>, or the QR method (<c>2</c>) on a path that
    /// calls the Fatourati SOAP API (impayés, confirmation, annulation), which the platform never does for
    /// QR. Raised by the shared <c>PaymentMethodCodeMapper</c> (<c>UnsupportedPaymentMethodException</c>);
    /// the literal is repeated here because Payment.Contracts does not reference the shared package, and
    /// a test pins the two together. Answers 400: the caller can fix the request.
    /// </summary>
    public const string PAYMENT_UNSUPPORTED_PAYMENT_METHOD = "PAYMENT_UNSUPPORTED_PAYMENT_METHOD";

    // Payment Not Found Errors
    public const string PAYMENT_NOT_FOUND = "PAYMENT_NOT_FOUND";
    public const string PAYMENT_PAYMENT_NOT_FOUND = "PAYMENT_PAYMENT_NOT_FOUND";
    public const string PAYMENT_TOKEN_REF_NOT_FOUND = "PAYMENT_TOKEN_REF_NOT_FOUND";
    public const string PAYMENT_NO_LAST_BILL_FOUND = "PAYMENT_NO_LAST_BILL_FOUND";

    // Validation Errors
    public const string PAYMENT_INVALID_TERMINAL = "PAYMENT_INVALID_TERMINAL";
    public const string PAYMENT_INVALID_PDV = "PAYMENT_INVALID_PDV";
    /// <summary>
    /// D11 — the <c>PdvId</c> registered on the terminal is not a GUID. The terminal ROW is wrong.
    /// Distinct from <see cref="PAYMENT_TERMINAL_PDV_NOT_FOUND"/>, which is raised when that id parses
    /// but names no PDV: the two used to share this code, this message and this Data key, so a caller
    /// could not tell "fix the terminal" from "the PDV is gone".
    /// </summary>
    public const string PAYMENT_INVALID_PDV_ID = "PAYMENT_INVALID_PDV_ID";

    /// <summary>
    /// D11 — the terminal's <c>PdvId</c> is a well-formed GUID that no PDV answers to. The terminal row
    /// is fine; the PDV it points at is missing (deleted, or never provisioned in this environment).
    /// </summary>
    public const string PAYMENT_TERMINAL_PDV_NOT_FOUND = "PAYMENT_TERMINAL_PDV_NOT_FOUND";
    public const string PAYMENT_INVALID_OPERATOR_ID = "PAYMENT_INVALID_OPERATOR_ID";
    public const string PAYMENT_INVALID_EXTERNAL_TERMINAL_ID_FORMAT = "PAYMENT_INVALID_EXTERNAL_TERMINAL_ID_FORMAT";
    public const string PAYMENT_INVALID_REFERENCE = "PAYMENT_INVALID_REFERENCE";
    public const string PAYMENT_INVALID_OPERATOR = "PAYMENT_INVALID_OPERATOR";
    public const string PAYMENT_INVALID_MERCHANT = "PAYMENT_INVALID_MERCHANT";
    public const string PAYMENT_INVALID_BILLER = "PAYMENT_INVALID_BILLER";
    public const string PAYMENT_INVALID_BILL = "PAYMENT_INVALID_BILL";
    public const string PAYMENT_TERMINAL_NOT_LINKED_TO_PDV = "PAYMENT_TERMINAL_NOT_LINKED_TO_PDV";

    /// <summary>
    /// The payment named a bill the terminal's merchant is not entitled to sell - it is not in the
    /// bill group resolved for that terminal, nearest wins from the terminal then its PDV.
    ///
    /// <para>
    /// Distinct from <see cref="PAYMENT_INVALID_BILL"/>, which means the bill does not exist at all.
    /// This one means it exists and is not yours, which is the question the payment path never asked:
    /// entitlement was enforced by filtering the catalogue a terminal is SHOWN and never re-checked
    /// on what it SUBMITS.
    /// </para>
    ///
    /// <para>
    /// Raised only where <c>Payment:Entitlement:RejectUnentitledBill</c> is on. Elsewhere the same
    /// decision is reached and logged as BILL_ENTITLEMENT_REFUSED without refusing, which is how this
    /// lands safely on an estate where a third of terminals have no bill group at all.
    /// </para>
    /// </summary>
    public const string PAYMENT_BILL_NOT_ENTITLED = "PAYMENT_BILL_NOT_ENTITLED";
    public const string PAYMENT_BILL_NOT_LINKED_TO_BILLER = "PAYMENT_BILL_NOT_LINKED_TO_BILLER";

    /// <summary>
    /// E1/S1.5 — the (operator, PDV, terminal) triple a request names is not one chain: the named PDV
    /// is not the child of the operator that owns it, or not the parent of the named terminal.
    /// Distinct from <see cref="PAYMENT_TERMINAL_NOT_LINKED_TO_PDV"/>, which the PUSH flow raises for
    /// its own inline terminal/PDV check and which stays as it is.
    /// </summary>
    public const string PAYMENT_ACTOR_HIERARCHY_INCONSISTENT = "PAYMENT_ACTOR_HIERARCHY_INCONSISTENT";

    /// <summary>
    /// E1/S1.4 — the deprecated <c>OperatorCode</c> body field disagrees with the operator DERIVED from
    /// the named terminal's PDV, and the node is configured to refuse rather than to record.
    ///
    /// <para>
    /// Raised only when <c>MultiMerchant:RejectDeprecatedOperatorCodeMismatch</c> is true. With the flag
    /// off — the default, and the shape every existing caller is deployed against — the same disagreement
    /// is logged as <c>E1/S1.4</c> and the DERIVED value is used. Either way the client's value is never
    /// transacted with: the flag decides whether a disagreeing caller is told, not which merchant is used.
    /// </para>
    /// </summary>
    public const string PAYMENT_OPERATOR_CODE_MISMATCH = "PAYMENT_OPERATOR_CODE_MISMATCH";

    /// <summary>
    /// E6/S6.2 — the request named a terminal in the HOST role: a multi-merchant box, which has no PDV
    /// and therefore no merchant to settle for. The box authenticates; the hosted terminals standing on
    /// it take the money. Deliberately its own code, raised BEFORE the terminal/PDV linkage check, so a
    /// box is never reported as "not linked to the PDV" — an operator chasing that message would go and
    /// attach a PDV to the box, which is precisely the mis-provisioning this rejects.
    /// </summary>
    public const string PAYMENT_TERMINAL_IS_HOST = "PAYMENT_TERMINAL_IS_HOST";

    /// <summary>
    /// E6/S6.1 — the request named a HOSTED terminal that does not stand on the box that authenticated.
    /// No token ever names a hosted terminal (ADR: anchor-only, resolve-at-check), so the parent link is
    /// verified on EVERY request rather than at mint time; a session for one box therefore buys nothing
    /// on the merchants of another. Also raised when a hosted terminal is named with no terminal session
    /// at all on a TPE-initiated flow: with nothing to compare the parent against, the request fails closed.
    /// </summary>
    public const string PAYMENT_TERMINAL_NOT_HOSTED_BY_CALLER = "PAYMENT_TERMINAL_NOT_HOSTED_BY_CALLER";

    /// <summary>
    /// E7/S7.4 — a return path (MethodSelection or CancellationRequest) echoed a terminal code that is
    /// not the one the payment belongs to. On a multi-merchant box every merchant's pushes arrive on the
    /// one host topic, so the device names the merchant it is answering for; that name is compared with
    /// the payment's own terminal row and never used to look anything up. Its own code because the fault
    /// is a mismatched ANSWER, not a missing or unlinked terminal — an operator seeing this is looking at
    /// a device answering for the wrong transaction, or at a replayed message.
    /// </summary>
    public const string PAYMENT_RETURNED_TERMINAL_MISMATCH = "PAYMENT_RETURNED_TERMINAL_MISMATCH";

    // Fatourati Errors
    public const string PAYMENT_FATOURATI_ERROR = "PAYMENT_FATOURATI_ERROR";
    public const string PAYMENT_NO_FATOURATI_RESPONSE = "PAYMENT_NO_FATOURATI_RESPONSE";

    // QR Code Errors
    public const string PAYMENT_QR_CODE_NOT_FOUND = "PAYMENT_QR_CODE_NOT_FOUND";

    // Confirmation Errors
    public const string PAYMENT_INVALID_STATE_FOR_DETAILS = "PAYMENT_INVALID_STATE_FOR_DETAILS";
    public const string PAYMENT_INVALID_STATE_FOR_CONFIRMATION = "PAYMENT_INVALID_STATE_FOR_CONFIRMATION";
    public const string PAYMENT_UNSUPPORTED_OPERATION = "PAYMENT_UNSUPPORTED_OPERATION";

    // Duplicate & Unexpected Errors
    public const string PAYMENT_DUPLICATE_EXTERNAL_REF = "PAYMENT_DUPLICATE_EXTERNAL_REF";
    public const string PAYMENT_CREATE_UNEXPECTED_ERROR = "PAYMENT_CREATE_UNEXPECTED_ERROR";
    public const string PAYMENT_RETRIEVE_LAST_BILL_UNEXPECTED_ERROR = "PAYMENT_RETRIEVE_LAST_BILL_UNEXPECTED_ERROR";
    public const string PAYMENT_RETRIEVE_QR_UNEXPECTED_ERROR = "PAYMENT_RETRIEVE_QR_UNEXPECTED_ERROR";

    // Cancellation Errors
    public const string PAYMENT_UNKNOWN_CANCELLATION_TYPE = "PAYMENT_UNKNOWN_CANCELLATION_TYPE";
    public const string PAYMENT_NOT_WAITING_FOR_TERMINAL_CANCELLATION = "PAYMENT_NOT_WAITING_FOR_TERMINAL_CANCELLATION";
    public const string PAYMENT_INVALID_STATE_FOR_CANCELLATION = "PAYMENT_INVALID_STATE_FOR_CANCELLATION";

    // System Errors
    public const string PAYMENT_ERROR_FETCHING_SYSTEM_KEYS = "PAYMENT_ERROR_FETCHING_SYSTEM_KEYS";
    public const string PAYMENT_TOKEN_GENERATION_FAILED = "PAYMENT_TOKEN_GENERATION_FAILED";
    public const string PAYMENT_CANNOT_SYNC_STATUS = "PAYMENT_CANNOT_SYNC_STATUS";

    // Authorization Errors
    public const string PAYMENT_USER_NOT_AUTHORIZED = "PAYMENT_USER_NOT_AUTHORIZED";
    public const string PAYMENT_MISSING_EXTERNAL_REF = "PAYMENT_MISSING_EXTERNAL_REF";
    public const string PAYMENT_MISSING_TRANSACTION_REF = "PAYMENT_MISSING_TRANSACTION_REF";
    public const string PAYMENT_NO_DECLARATIVE_METHODS_ENABLED = "PAYMENT_NO_DECLARATIVE_METHODS_ENABLED";
    public const string PAYMENT_NO_FATOURATI_STATUS_RESPONSE = "PAYMENT_NO_FATOURATI_STATUS_RESPONSE";
    public const string PAYMENT_NO_FORM_FOUND = "PAYMENT_NO_FORM_FOUND";
    public const string PAYMENT_PAYMENT_METHOD_NOT_ENABLED = "PAYMENT_PAYMENT_METHOD_NOT_ENABLED";

    // PDV & Terminal Errors
    public const string PAYMENT_PDV_NOT_FOUND = "PAYMENT_PDV_NOT_FOUND";
    public const string PAYMENT_TERMINAL_NOT_FOUND = "PAYMENT_TERMINAL_NOT_FOUND";

    // HTTP Status Codes (for specific errors)
    public const string ERROR_404 = "ERROR_404";
    public const string ERROR_500 = "ERROR_500";

    // Aggregator Errors
    public const string AGGREGATOR_PDV_CODE_REQUIRED = "AGGREGATOR_PDV_CODE_REQUIRED";
    public const string AGGREGATOR_MERCHANT_CODE_REQUIRED = "AGGREGATOR_MERCHANT_CODE_REQUIRED";
    public const string AGGREGATOR_STORE_CODE_REQUIRED = "AGGREGATOR_STORE_CODE_REQUIRED";
    public const string AGGREGATOR_REQUEST_PAYLOAD_NULL = "AGGREGATOR_REQUEST_PAYLOAD_NULL";
    public const string AGGREGATOR_INVALID_TERMINAL_ID = "AGGREGATOR_INVALID_TERMINAL_ID";
    public const string AGGREGATOR_AUTH_TOKEN_MISSING = "AGGREGATOR_AUTH_TOKEN_MISSING";
    public const string AGGREGATOR_TOKEN_RETRIEVAL_FAILED = "AGGREGATOR_TOKEN_RETRIEVAL_FAILED";
    public const string AGGREGATOR_HEADER_ASSIGNMENT_FAILED = "AGGREGATOR_HEADER_ASSIGNMENT_FAILED";
    public const string AGGREGATOR_CONNECTION_ERROR = "AGGREGATOR_CONNECTION_ERROR";
    public const string AGGREGATOR_REQUEST_TIMEOUT = "AGGREGATOR_REQUEST_TIMEOUT";
    public const string AGGREGATOR_UNEXPECTED_ERROR = "AGGREGATOR_UNEXPECTED_ERROR";
    public const string AGGREGATOR_TOKEN_NOT_FOUND = "AGGREGATOR_TOKEN_NOT_FOUND";
    public const string AGGREGATOR_BAD_REQUEST = "AGGREGATOR_BAD_REQUEST";
    public const string AGGREGATOR_UNAUTHORIZED = "AGGREGATOR_UNAUTHORIZED";
    public const string AGGREGATOR_COMMUNICATION_ERROR = "AGGREGATOR_COMMUNICATION_ERROR";
    public const string AGGREGATOR_STORE_API_KEY_MISSING = "AGGREGATOR_STORE_API_KEY_MISSING";
    public const string AGGREGATOR_INVALID_TOKEN_RESPONSE_FORMAT = "AGGREGATOR_INVALID_TOKEN_RESPONSE_FORMAT";
    public const string AGGREGATOR_EMPTY_TOKEN_RESPONSE = "AGGREGATOR_EMPTY_TOKEN_RESPONSE";

    // Token Errors
    public const string AGGREGATOR_TOKEN_CACHE_WRITE_FAILED = "AGGREGATOR_TOKEN_CACHE_WRITE_FAILED";
    public const string AGGREGATOR_TOKEN_ACCESS_TOKEN_FAILED = "AGGREGATOR_TOKEN_ACCESS_TOKEN_FAILED";

    // Fatourati Status Errors
    public const string FATOURATI_STATUS_AUTH_TOKEN_MISSING = "FATOURATI_STATUS_AUTH_TOKEN_MISSING";
    public const string FATOURATI_STATUS_COMMUNICATION_ERROR = "FATOURATI_STATUS_COMMUNICATION_ERROR";
    public const string FATOURATI_STATUS_CONNECTION_ERROR = "FATOURATI_STATUS_CONNECTION_ERROR";
    public const string FATOURATI_STATUS_FORBIDDEN = "FATOURATI_STATUS_FORBIDDEN";
    public const string FATOURATI_STATUS_HEADER_ASSIGNMENT_FAILED = "FATOURATI_STATUS_HEADER_ASSIGNMENT_FAILED";
    public const string FATOURATI_STATUS_INVALID_REF_TX_FATOURATI_LENGTH = "FATOURATI_STATUS_INVALID_REF_TX_FATOURATI_LENGTH";
    public const string FATOURATI_STATUS_REF_TX_FATOURATI_REQUIRED = "FATOURATI_STATUS_REF_TX_FATOURATI_REQUIRED";
    public const string FATOURATI_STATUS_REF_TX_SYS_PMT_REQUIRED = "FATOURATI_STATUS_REF_TX_SYS_PMT_REQUIRED";
    public const string FATOURATI_STATUS_REF_TX_SYS_PMT_TOO_LONG = "FATOURATI_STATUS_REF_TX_SYS_PMT_TOO_LONG";
    public const string FATOURATI_STATUS_REQUEST_TIMEOUT = "FATOURATI_STATUS_REQUEST_TIMEOUT";
    public const string FATOURATI_STATUS_TOKEN_RETRIEVAL_FAILED = "FATOURATI_STATUS_TOKEN_RETRIEVAL_FAILED";
    public const string FATOURATI_STATUS_UNAUTHORIZED = "FATOURATI_STATUS_UNAUTHORIZED";
    public const string FATOURATI_STATUS_UNEXPECTED_ERROR = "FATOURATI_STATUS_UNEXPECTED_ERROR";
    public const string FATOURATI_STATUS_VALIDATION_ERROR = "FATOURATI_STATUS_VALIDATION_ERROR";
    public const string FATOURATI_STATUS_AUTH_FAILED = "FATOURATI_STATUS_AUTH_FAILED";
    public const string FATOURATI_STATUS_INVALID_AUTH_RESPONSE_FORMAT = "FATOURATI_STATUS_INVALID_AUTH_RESPONSE_FORMAT";

    // Fatourati Connection Errors
    public const string FATOURATI_CONNECTION_HTTP_ERROR = "FATOURATI_CONNECTION_HTTP_ERROR";
    public const string FATOURATI_CONNECTION_TIMEOUT = "FATOURATI_CONNECTION_TIMEOUT";
    public const string FATOURATI_CONNECTION_HTTP_REQUEST_EXCEPTION = "FATOURATI_CONNECTION_HTTP_REQUEST_EXCEPTION";
    public const string FATOURATI_CONNECTION_UNEXPECTED_ERROR = "FATOURATI_CONNECTION_UNEXPECTED_ERROR";

    // Validation Errors
    public const string VALIDATION_TERMINAL_REFERENCE_NOT_FOUND = "VALIDATION_TERMINAL_REFERENCE_NOT_FOUND";
    public const string VALIDATION_TERMINAL_REFERENCE_INVALID = "VALIDATION_TERMINAL_REFERENCE_INVALID";
    public const string VALIDATION_TOTAL_AMOUNT_MISMATCH = "VALIDATION_TOTAL_AMOUNT_MISMATCH";
    public const string VALIDATION_TOTAL_AMOUNT_MUST_BE_GREATER_THAN_ZERO = "VALIDATION_TOTAL_AMOUNT_MUST_BE_GREATER_THAN_ZERO";
    public const string VALIDATION_AT_LEAST_ONE_ARTICLE_REQUIRED = "VALIDATION_AT_LEAST_ONE_ARTICLE_REQUIRED";
    public const string VALIDATION_ARTICLE_ID_REQUIRED = "VALIDATION_ARTICLE_ID_REQUIRED";
    public const string VALIDATION_ARTICLE_PRICE_MUST_BE_GREATER_THAN_ZERO = "VALIDATION_ARTICLE_PRICE_MUST_BE_GREATER_THAN_ZERO";
    public const string VALIDATION_QR_CODE_NULL_OR_EMPTY = "VALIDATION_QR_CODE_NULL_OR_EMPTY";
    public const string VALIDATION_QR_CODE_MUST_BE_VALID_BASE64_PNG = "VALIDATION_QR_CODE_MUST_BE_VALID_BASE64_PNG";
    public const string VALIDATION_QR_CODE_INVALID_BASE64 = "VALIDATION_QR_CODE_INVALID_BASE64";
    public const string VALIDATION_QR_CODE_CONTENT_INVALID = "VALIDATION_QR_CODE_CONTENT_INVALID";
    public const string VALIDATION_INVALID_AMOUNT_VALUE = "VALIDATION_INVALID_AMOUNT_VALUE";
    public const string VALIDATION_FORM_VALIDATION_FAILED = "VALIDATION_FORM_VALIDATION_FAILED";

    // Timeout Config Errors
    public const string TIMEOUT_CONFIG_DEFAULT_NOT_FOUND = "TIMEOUT_CONFIG_DEFAULT_NOT_FOUND";
    public const string TIMEOUT_CONFIG_DEFAULT_DISABLED = "TIMEOUT_CONFIG_DEFAULT_DISABLED";
    public const string TIMEOUT_CONFIG_CODE_ALREADY_EXISTS = "TIMEOUT_CONFIG_CODE_ALREADY_EXISTS";
    public const string TIMEOUT_CONFIG_DEFAULT_ALREADY_EXISTS = "TIMEOUT_CONFIG_DEFAULT_ALREADY_EXISTS";
    public const string TIMEOUT_CONFIG_CANNOT_DELETE_LAST_DEFAULT = "TIMEOUT_CONFIG_CANNOT_DELETE_LAST_DEFAULT";

    // Refund Errors
    public const string REFUND_TRANSACTION_NOT_FOUND = "REFUND_TRANSACTION_NOT_FOUND";
    public const string REFUND_TOKEN_NOT_FOUND = "REFUND_TOKEN_NOT_FOUND";
    public const string REFUND_TRANSACTION_ALREADY_REFUNDED = "REFUND_TRANSACTION_ALREADY_REFUNDED";
    public const string REFUND_AMOUNT_INCORRECT = "REFUND_AMOUNT_INCORRECT";

    // Cryptography Errors
    public const string CRYPTOGRAPHY_INVALID_AES_PRIVATE_KEY = "CRYPTOGRAPHY_INVALID_AES_PRIVATE_KEY";

    // Payment Helper Errors
    public const string PAYMENT_CODE_AUTORISATION_REQUIRED = "PAYMENT_CODE_AUTORISATION_REQUIRED";
    public const string PAYMENT_INVALID_PAYMENT_FLOW = "PAYMENT_INVALID_PAYMENT_FLOW";

    // Terminal Serial Number Error
    public const string TERMINAL_SERIAL_NUMBER_MISMATCH = "TERMINAL_SERIAL_NUMBER_MISMATCH";

    // ── Directory (MerchantConfiguration over gRPC) ─────────────────────────────────────────────
    // Raised by GrpcErrorTranslator when the configuration service answers a refusal. Before these
    // existed, every one of those refusals reached the caller as an untyped RpcException that ABP
    // rendered as "code": null with a stringified exception for a message.

    /// <summary>
    /// The PDV a request resolves to names an owning operator that does not exist. The terminal and
    /// the PDV are both fine; <c>PointsOfServices.ParentActorId</c> points at nothing.
    ///
    /// <para>
    /// Observed on QA on 2026-09-09: PDV <c>1488000001</c> holds
    /// <c>3fa85f64-5717-4562-b3fc-2c963f66afa6</c>, which is the GUID Swagger fills its example
    /// request with — so the row was almost certainly created by submitting the Swagger form
    /// unedited. <c>POST /api/payment/initiate</c> answered HTTP 500. It is a mis-provisioned row,
    /// not a server fault, and a 400 says so.
    /// </para>
    /// </summary>
    public const string PAYMENT_PDV_OWNER_NOT_RESOLVED = "PAYMENT_PDV_OWNER_NOT_RESOLVED";

    /// <summary>
    /// The configuration service could not be reached or failed while answering. Nothing the caller
    /// sent is wrong, and retrying the same request later is the right response — which is exactly
    /// what the caller could NOT tell while every refusal also arrived as an Internal.
    /// </summary>
    public const string PAYMENT_DIRECTORY_UNAVAILABLE = "PAYMENT_DIRECTORY_UNAVAILABLE";

    /// <summary>
    /// The configuration service rejected what WE sent it as malformed. A defect on this side of the
    /// hop, surfaced with its own code so it is never mistaken for the caller's bad request.
    /// </summary>
    public const string PAYMENT_DIRECTORY_REQUEST_REJECTED = "PAYMENT_DIRECTORY_REQUEST_REJECTED";
}
