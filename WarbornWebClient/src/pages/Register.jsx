import { useState } from "react"
import { Link, useNavigate } from "react-router-dom"
import { authApi } from "../api/auth"
import { useAsyncAction } from "../hooks/useAsyncAction"
import { usePageTitle } from "../hooks/usePageTitle"
import { TextInput } from "../components/TextInput"
import { ErrorMessage } from "../components/ErrorMessage"
import "../global.css"
import "./pages-css/Register.css"

export const Register = () => {
    const navigate = useNavigate()
    const [form, setForm] = useState({
        name: "",
        email: "",
        password: "",
        confirmPassword: "",
    })
    const [formError, setFormError] = useState("")

    usePageTitle("Register")

    const { error: requestError, pending, run: submitRegistration } = useAsyncAction(
        (payload) => authApi.register(payload),
        {
            onSuccess: () => {
                navigate("/", { state: { registered: true } })
            },
        }
    )

    const handleSubmit = () => {
        setFormError("")

        if (!form.name.trim()) {
            setFormError("Name is required.")
            return
        }

        if (!form.email.trim()) {
            setFormError("Email is required")
            return
        }

        if (!form.password.trim()) {
            setFormError("Password is required")
            return
        }

        if (form.password !== form.confirmPassword) {
            setFormError("Password do not match.")
            return
        }

        submitRegistration({
            name: form.name,
            email: form.email,
            password: form.password,
        })
    }

    const handleField = (field) => (val) => {
        setForm((previous) => ({ ...previous, [field]: val }))
    }

    const error = formError || requestError?.message || ""

    return (
        <div>
            <header className="welcome-text">
                <h1 >Enlist</h1>
                <br />
            </header>
            <main>
                <div className="register-section" >

                    <TextInput
                        label="Name:"
                        value={form.name}
                        onChange={handleField("name")}
                        autoComplete="name" />
                    <TextInput
                        label="Email:"
                        value={form.email}
                        onChange={handleField("email")}
                        autoComplete="email" />
                    <TextInput
                        label="Password:"
                        value={form.password}
                        onChange={handleField("password")}
                        type="password" />
                    <TextInput
                        label="Confirm Password:"
                        value={form.confirmPassword}
                        onChange={handleField("confirmPassword")}
                        type="password" />

                    <ErrorMessage error={error} />
                    <div style={{ alignSelf: "flex-start" }}>
                        <button onClick={handleSubmit} disabled={pending}>
                            {pending ? "Registering..." : "Register"}
                        </button>
                    </div>

                    <p>Already a member ? <Link to="/#login-section">login</Link></p>
                </div>
            </main>
        </div>
    )
}

export default Register
