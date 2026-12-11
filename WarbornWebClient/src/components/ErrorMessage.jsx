export const ErrorMessage = ({ error, id, className = "" }) => {
    if (!error) return null

    return (
        <p id={id} className={`error-message ${className}`.trim()} role="alert">
            {error}
        </p>
    )
}
