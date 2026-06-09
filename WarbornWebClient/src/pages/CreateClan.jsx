import React from "react"
import { useState } from "react"
import { useNavigate } from "react-router-dom"
import { createClan } from "../services/api"
import { useAuth } from "../context/AuthContext"
import { TextInput } from "../components/TextInput"
import { ErrorMessage } from "../components/ErrorMessage"
import "../global.css"
import "./pages-css/CreateClan.css"

export const CreateClan = () => {
    const { token, updateUser } = useAuth()
    const navigate = useNavigate()
    const [form, setForm] = useState({
        name: "",
        description: "",
    })

    const [error, setError] = useState("")
    const [loading, setLoading] = useState(false)

    const handleSubmit = async () => {
        setError("")

        if (!form.name.trim()) {
            setError("Name is required.")
            return
        }

        setLoading(true)
        try {
            const data = await createClan(token, form.name, form.description)
            updateUser({ clanId: data.id, clanRole: "Leader" })
            navigate("/clan")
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
                <h1 >Establish Your Clan</h1>
                <br />
            </header>
            <main>
                <div className="create-clan-section" >

                    <TextInput
                        label="Name:"
                        value={form.name}
                        onChange={handleField("name")}
                        autoComplete="name" />
                    <TextInput
                        label="Description:"
                        value={form.description}
                        onChange={handleField("description")}
                        multiline
                        autoComplete="description" />

                    <ErrorMessage error={error} />
                    <div style={{ alignSelf: "flex-start" }}>
                        <button onClick={handleSubmit} disabled={loading}>
                            {loading ? "Establishing Clan..." : "Establish Clan"}
                        </button>
                    </div>
                </div>
            </main>
        </div>
    )
}

export default CreateClan