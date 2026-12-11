import { useId } from "react"

export const TextInput = ({
    label,
    value,
    onChange,
    multiline = false,
    error,
    hint,
    id,
    className = "",
    ...restProps
}) => {
    const generatedId = useId()
    const inputId = id ?? generatedId
    const hintId = hint ? `${inputId}-hint` : undefined
    const errorId = error ? `${inputId}-error` : undefined
    const describedBy = [hintId, errorId].filter(Boolean).join(" ") || undefined
    const sharedProps = {
        ...restProps,
        id: inputId,
        value: value ?? "",
        onChange: (event) => onChange(event.target.value),
        "aria-invalid": error ? "true" : undefined,
        "aria-describedby": describedBy,
    }

    return (
        <div className={`text-input ${className}`.trim()}>
            <label htmlFor={inputId}>{label}</label>
            {multiline
                ? <textarea {...sharedProps} />
                : <input {...sharedProps} />}
            {hint && <span id={hintId} className="field-hint">{hint}</span>}
            {error && <span id={errorId} className="field-error" role="alert">{error}</span>}
        </div>
    )
}
