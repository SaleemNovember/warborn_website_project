import { useState } from "react"
import { useNavigate } from "react-router-dom"
import { clansApi } from "../api/clans"
import { useAuth } from "../context/AuthContext"
import { useAsyncAction } from "../hooks/useAsyncAction"
import { usePageTitle } from "../hooks/usePageTitle"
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
    const [formError, setFormError] = useState("")

    usePageTitle("Create clan")

    const { error: requestError, pending, run: submitClan } = useAsyncAction(
        (payload) => clansApi.create(token, payload),
        {
            onSuccess: (data) => {
                updateUser({ clanId: data.id, clanRole: "Leader" })
                navigate("/clan")
            },
        }
    )

    const handleSubmit = () => {
        setFormError("")

        if (!form.name.trim()) {
            setFormError("Name is required.")
            return
        }

        submitClan({
            name: form.name,
            description: form.description,
        })
    }

    const handleField = (field) => (val) => {
        setForm((previous) => ({ ...previous, [field]: val }))
    }

    const error = formError || requestError?.message || ""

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
                        <button onClick={handleSubmit} disabled={pending}>
                            {pending ? "Establishing Clan..." : "Establish Clan"}
                        </button>
                    </div>
                </div>
            </main>
        </div>
    )
}

export default CreateClan
