export interface Business {
  id: string;
  name?: string | null;
  description?: string | null;
  address?: string | null;
  imageURL?: string | null;
  businessTypeID: string;
  businessTypeName?: string | null;
}