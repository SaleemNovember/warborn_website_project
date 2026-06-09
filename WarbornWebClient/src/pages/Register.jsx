import React from "react"
import { useState } from "react"
import { Navigate, Link, useNavigate } from "react-router-dom"
import { registerUser } from "../services/api"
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

    const [error, setError] = useState("")
    const [loading, setLoading] = useState(false)

    const handleSubmit = async () => {

        setError("")

        if (!form.name.trim()) {
            setError("Name is required.")
            return
        }

        if (!form.email.trim()) {
            setError("Email is required")
            return
        }

        if (!form.password.trim()) {
            setError("Password is required")
            return
        }

        if (form.password !== form.confirmPassword) {
            setError("Password do not match.")
            return
        }

        setLoading(true)
        try {
            await registerUser({
                name: form.name,
                email: form.email,
                password: form.password,
            })
            navigate("/", { state: { registered: true } })
        } catch (err) {
            setError(err.message)
        } finally {
            setLoading(false)
        }
    }

    const handleField = (field) => (val) => {
        setForm(prev => ({ ...prev, [field]: val }))
    }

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
                        <button onClick={handleSubmit} disabled={loading}>
                            {loading ? "Registering..." : "Register"}
                        </button>
                    </div>

                    <p>Already a member ? <Link to="/#login-section">login</Link></p>
                </div>
            </main>
        </div>
    )
}

export default Register