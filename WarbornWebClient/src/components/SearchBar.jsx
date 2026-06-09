import React from "react";

export const SearchBar = ({ label = "Search:", value, onChange }) => {
    return (
        <div>
            <span>{label}</span>
            <input
                style={{ marginRight: "20px" }}
                type="text"
                value={value}
                onChange={(e) => onChange(e.target.value)}
            />
        </div>
    )
}