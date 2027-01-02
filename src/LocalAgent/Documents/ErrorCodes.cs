namespace LocalAgent.Documents;

/// <summary>
/// The codes of a refused document. They are part of the contract (docs/architecture/contracts.md#error-codes): add one if
/// needed, but do not rename one and do not change its meaning. The text of a message is free.
/// </summary>
internal static class ErrorCodes
{
    // The file as a whole
    public const string TooLarge = "plan.too_large";
    public const string Encoding = "plan.encoding";
    public const string Character = "plan.character";
    public const string Empty = "plan.empty";

    // The YAML profile
    public const string Syntax = "plan.syntax";
    public const string MultipleDocuments = "plan.multiple_documents";
    public const string Directive = "plan.directive";
    public const string Alias = "plan.alias";
    public const string Tag = "plan.tag";
    public const string MergeKey = "plan.merge_key";
    public const string InvalidKey = "plan.invalid_key";
    public const string DuplicateKey = "plan.duplicate_key";
    public const string Null = "plan.null";
    public const string IntegerRange = "plan.integer_range";
    public const string TooDeep = "plan.too_deep";
    public const string TooManyNodes = "plan.too_many_nodes";
    public const string ScalarTooLong = "plan.scalar_too_long";

    // The contract
    public const string UnsupportedVersion = "plan.unsupported_version";
    public const string UnknownField = "plan.unknown_field";
    public const string MissingField = "plan.missing_field";
    public const string WrongType = "plan.wrong_type";
    public const string Length = "plan.length";
    public const string Pattern = "plan.pattern";

    // The registry. The form of the plan is valid
    public const string UnknownCapability = "plan.unknown_capability";
}
