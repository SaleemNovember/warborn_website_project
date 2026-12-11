import { useState } from "react"
import { Link, useNavigate } from "react-router-dom"
import { authApi } from "../api/auth"
import { ErrorMessage } from "../components/ErrorMessage"
import { TextInput } from "../components/TextInput"
import { useAsyncAction } from "../hooks/useAsyncAction"
import { usePageTitle } from "../hooks/usePageTitle"
import "../global.css"

const EMAIL_PATTERN = /^[^\s@]+@[^\s@]+\.[^\s@]+$/
const MIN_PASSWORD_LENGTH = 8
const MAX_PASSWORD_BYTES = 72

const passwordByteLength = (value) => new TextEncoder().encode(value).length

const Register = () => {
    const navigate = useNavigate()
    const [form, setForm] = useState({
        name: "",
        email: "",
        password: "",
        confirmPassword: "",
    })
    const [fieldErrors, setFieldErrors] = useState({})

    usePageTitle("Register")

    const { error: requestError, pending, run: submitRegistration } = useAsyncAction(
        (payload) => authApi.register(payload),
        {
            onSuccess: () => {
                navigate("/", { state: { registered: true } })
            },
        }
    )

    const handleField = (field) => (value) => {
        setForm((previous) => ({ ...previous, [field]: value }))
        setFieldErrors((previous) => {
            if (!previous[field]) return previous

            const next = { ...previous }
            delete next[field]
            return next
        })
    }

    const validate = () => {
        const nextErrors = {}

        if (!form.name.trim()) nextErrors.name = "Name is required."

        if (!form.email.trim()) {
            nextErrors.email = "Email is required."
        } else if (!EMAIL_PATTERN.test(form.email.trim())) {
            nextErrors.email = "Enter a valid email address."
        }

        if (!form.password) {
            nextErrors.password = "Password is required."
        } else if (form.password.length < MIN_PASSWORD_LENGTH) {
            nextErrors.password = "Password must be at least 8 characters."
        } else if (passwordByteLength(form.password) > MAX_PASSWORD_BYTES) {
            nextErrors.password = "Password is too long (maximum 72 bytes)."
        }

        if (form.password !== form.confirmPassword) {
            nextErrors.confirmPassword = "Passwords do not match."
        }

        setFieldErrors(nextErrors)

        const firstInvalid = ["name", "email", "password", "confirmPassword"]
            .find((field) => nextErrors[field])

        if (firstInvalid) {
            document.getElementById(`register-${firstInvalid}`)?.focus()
        }

        return Object.keys(nextErrors).length === 0
    }

    const handleSubmit = (event) => {
        event.preventDefault()

        if (!validate()) return

        submitRegistration({
            name: form.name.trim(),
            email: form.email.trim(),
            password: form.password,
        })
    }

    return (
        <div>
            <header className="welcome-text">
                <h1>Enlist</h1>
            </header>

            <main>
                <form className="form-card" onSubmit={handleSubmit} noValidate>
                    <TextInput
                        id="register-name"
                        label="Name:"
                        value={form.name}
                        onChange={handleField("name")}
                        autoComplete="name"
                        maxLength={50}
                        error={fieldErrors.name}
                    />
                    <TextInput
                        id="register-email"
                        label="Email:"
                        type="email"
                        inputMode="email"
                        value={form.email}
                        onChange={handleField("email")}
                        autoComplete="email"
                        maxLength={254}
                        error={fieldErrors.email}
                    />
                    <TextInput
                        id="register-password"
                        label="Password:"
                        type="password"
                        value={form.password}
                        onChange={handleField("password")}
                        autoComplete="new-password"
                        error={fieldErrors.password}
                        hint="At least 8 characters; at most 72 bytes."
                    />
                    <TextInput
                        id="register-confirmPassword"
                        label="Confirm Password:"
                        type="password"
                        value={form.confirmPassword}
                        onChange={handleField("confirmPassword")}
                        autoComplete="new-password"
                        error={fieldErrors.confirmPassword}
                    />

                    <ErrorMessage error={requestError?.message} />

                    <div className="button-row">
                        <button type="submit" disabled={pending}>
                            {pending ? "Registering..." : "Register"}
                        </button>
                    </div>

                    <p>Already a member? <Link to="/#login-section">Login</Link></p>
                </form>
            </main>
        </div>
    )
}

export default Register
