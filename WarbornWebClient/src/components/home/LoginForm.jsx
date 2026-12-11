import { useState } from "react"
import { useLocation, useNavigate } from "react-router-dom"
import { authApi } from "../../api/auth"
import { useAuth } from "../../context/AuthContext"
import { useAsyncAction } from "../../hooks/useAsyncAction"
import { ErrorMessage } from "../ErrorMessage"
import { TextInput } from "../TextInput"

const LoginForm = () => {
    const navigate = useNavigate()
    const location = useLocation()
    const { login } = useAuth()
    const [form, setForm] = useState({ email: "", password: "" })
    const [fieldErrors, setFieldErrors] = useState({})
    const [forgotNotice, setForgotNotice] = useState("")

    const { error: requestError, pending, run: submitLogin } = useAsyncAction(
        (payload) => authApi.login(payload),
        {
            onSuccess: (data) => {
                const { token: tokenValue, ...userData } = data

                login(tokenValue, userData)
                navigate(location.state?.from ?? "/", { replace: true })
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

        if (!form.email.trim()) nextErrors.email = "Email is required."
        if (!form.password) nextErrors.password = "Password is required."

        setFieldErrors(nextErrors)

        const firstInvalid = ["email", "password"].find((field) => nextErrors[field])
        if (firstInvalid) {
            document.getElementById(`login-${firstInvalid}`)?.focus()
        }

        return Object.keys(nextErrors).length === 0
    }

    const handleSubmit = (event) => {
        event.preventDefault()
        setForgotNotice("")

        if (!validate()) return

        submitLogin({ email: form.email.trim(), password: form.password })
    }

    const registered = Boolean(location.state?.registered)

    return (
        <section className="login-section" id="login-section" aria-labelledby="login-heading">
            <h2 id="login-heading">Login</h2>
            {registered && (
                <p className="form-success" role="status">
                    Registration successful. Please log in.
                </p>
            )}

            <form className="login-form" onSubmit={handleSubmit} noValidate>
                <TextInput
                    id="login-email"
                    label="Email:"
                    type="email"
                    inputMode="email"
                    autoComplete="email"
                    value={form.email}
                    onChange={handleField("email")}
                    error={fieldErrors.email}
                />
                <TextInput
                    id="login-password"
                    label="Password:"
                    type="password"
                    autoComplete="current-password"
                    value={form.password}
                    onChange={handleField("password")}
                    error={fieldErrors.password}
                />

                <ErrorMessage error={requestError?.message} />

                <button
                    type="button"
                    className="forgot-button"
                    aria-expanded={Boolean(forgotNotice)}
                    onClick={() => setForgotNotice("Password reset is not available yet. Please contact an administrator.")}
                >
                    Forgot password?
                </button>
                {forgotNotice && <p className="form-success" role="status">{forgotNotice}</p>}

                <div className="login-actions">
                    <button type="submit" disabled={pending}>
                        {pending ? "Logging in..." : "Login"}
                    </button>
                    <button type="button" onClick={() => navigate("/register")}>Register</button>
                </div>
            </form>
        </section>
    )
}

export default LoginForm
