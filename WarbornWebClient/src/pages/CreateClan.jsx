import { useState } from "react"
import { useNavigate } from "react-router-dom"
import { clansApi } from "../api/clans"
import { ErrorMessage } from "../components/ErrorMessage"
import { TextInput } from "../components/TextInput"
import { useAuth } from "../context/AuthContext"
import { useAsyncAction } from "../hooks/useAsyncAction"
import { usePageTitle } from "../hooks/usePageTitle"
import "../global.css"

const CreateClan = () => {
    const { token, updateUser } = useAuth()
    const navigate = useNavigate()
    const [form, setForm] = useState({ name: "", description: "" })
    const [fieldErrors, setFieldErrors] = useState({})

    usePageTitle("Create clan")

    const { error: requestError, pending, run: submitClan } = useAsyncAction(
        (payload) => clansApi.create(token, payload),
        {
            onSuccess: (data) => {
                updateUser({
                    clanId: data.id,
                    clanName: data.name,
                    clanRole: "Leader",
                })
                navigate("/clan/manage", { replace: true })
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

    const handleSubmit = (event) => {
        event.preventDefault()

        const nextErrors = {}

        if (!form.name.trim()) nextErrors.name = "Name is required."

        setFieldErrors(nextErrors)

        if (nextErrors.name) {
            document.getElementById("create-clan-name")?.focus()
            return
        }

        submitClan({
            name: form.name.trim(),
            description: form.description.trim() || null,
        })
    }

    return (
        <div>
            <header className="welcome-text">
                <h1>Establish Your Clan</h1>
            </header>

            <main>
                <form className="form-card" onSubmit={handleSubmit} noValidate>
                    <TextInput
                        id="create-clan-name"
                        label="Name:"
                        value={form.name}
                        onChange={handleField("name")}
                        autoComplete="off"
                        maxLength={50}
                        error={fieldErrors.name}
                        hint="Up to 50 characters."
                    />
                    <TextInput
                        id="create-clan-description"
                        label="Description:"
                        value={form.description}
                        onChange={handleField("description")}
                        multiline
                        rows={4}
                        hint="Optional. Tell players what your clan is about."
                    />

                    <ErrorMessage error={requestError?.message} />

                    <div className="button-row">
                        <button type="submit" disabled={pending}>
                            {pending ? "Establishing Clan..." : "Establish Clan"}
                        </button>
                    </div>
                </form>
            </main>
        </div>
    )
}

export default CreateClan
