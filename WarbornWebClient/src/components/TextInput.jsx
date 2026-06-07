import React from "react";
import { useState } from "react";

export const TextInput = ({
    label,
    value,
    onChange,
    multiline = false,
    ...restProps
}) => {

    const handleChange = (e) => {
        const rawValue = e.target.value

        if (rawValue === "") {
            onChange("")
            return
        }
        onChange(rawValue)
    }

    return (
        <div className="text-input">
            <label>{label}</label>
            {multiline
                ? <textarea
                    {...restProps}
                    value={value ?? ""}
                    onChange={handleChange} />
                : <input
                    {...restProps}
                    value={value ?? ""}
                    onChange={handleChange} />
            }
        </div>
    )
}