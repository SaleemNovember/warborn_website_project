import { useId } from "react"

export const SearchBar = ({ label = "Search:", value, onChange, id }) => {
    const generatedId = useId()
    const inputId = id ?? generatedId

    return (
        <div className="search-bar" role="search">
            <label htmlFor={inputId}>{label}</label>
            <input
                id={inputId}
                type="search"
                value={value}
                onChange={(event) => onChange(event.target.value)}
            />
        </div>
    )
}
